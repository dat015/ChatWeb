import { HubConnectionBuilder, LogLevel, type HubConnection } from '@microsoft/signalr';
import type { Message, MessageDeletedEvent, PresenceChangedEvent, TypingEvent } from '../../shared/api/types';
import { sessionStore } from '../../shared/auth/sessionStore';

export type ConnectionState = 'connecting' | 'connected' | 'reconnecting' | 'disconnected';

export interface ChatHubHandlers {
  onMessageReceived: (message: Message) => void;
  onMessageDeleted: (event: MessageDeletedEvent) => void;
  onUserTyping: (event: TypingEvent) => void;
  onPresenceChanged: (event: PresenceChangedEvent) => void;
  onStateChanged: (state: ConnectionState) => void;
  /** Kết nối lại sau khi bị rớt: có thể đã lỡ sự kiện, cần tải lại dữ liệu. */
  onResynced: () => void;
}

const RECONNECT_DELAYS_MS = [0, 2_000, 5_000, 10_000, 30_000];
const MAX_RETRY_DELAY_MS = 30_000;

const delay = (ms: number) => new Promise<void>((resolve) => window.setTimeout(resolve, ms));

/**
 * Bọc HubConnection của SignalR (Facade): phần còn lại của app không cần biết SignalR,
 * chỉ gọi sendMessage()/notifyTyping() và nhận callback.
 *
 * Tự kết nối lại 2 tầng:
 *  1. withAutomaticReconnect: rớt mạng ngắn thì SignalR tự nối lại.
 *  2. Nếu hết lượt thử (hoặc lần kết nối đầu thất bại) thì tự thử lại với độ trễ tăng dần (exponential backoff).
 */
export class ChatHubClient {
  private readonly connection: HubConnection;
  private readonly handlers: ChatHubHandlers;
  private stopped = false;

  constructor(handlers: ChatHubHandlers) {
    this.handlers = handlers;
    this.connection = new HubConnectionBuilder()
      .withUrl('/hubs/chat', {
        // Gọi mỗi lần (re)connect: luôn lấy token còn hạn, tự refresh nếu cần.
        accessTokenFactory: async () => (await sessionStore.getAccessToken()) ?? '',
      })
      .withAutomaticReconnect(RECONNECT_DELAYS_MS)
      .configureLogging(LogLevel.Warning)
      .build();

    this.connection.on('MessageReceived', handlers.onMessageReceived);
    this.connection.on('MessageDeleted', handlers.onMessageDeleted);
    this.connection.on('UserTyping', handlers.onUserTyping);
    this.connection.on('PresenceChanged', handlers.onPresenceChanged);

    this.connection.onreconnecting(() => handlers.onStateChanged('reconnecting'));
    this.connection.onreconnected(() => {
      handlers.onStateChanged('connected');
      handlers.onResynced();
    });
    this.connection.onclose(() => {
      handlers.onStateChanged('disconnected');
      if (!this.stopped) void this.connectWithRetry().then((connected) => connected && handlers.onResynced());
    });
  }

  async start(): Promise<void> {
    this.stopped = false;
    await this.connectWithRetry();
  }

  async stop(): Promise<void> {
    this.stopped = true;
    await this.connection.stop();
  }

  /** Trả về tin nhắn đã lưu trên server (có Id thật). Ném lỗi nếu server từ chối. */
  sendMessage(conversationId: string, content: string): Promise<Message> {
    return this.connection.invoke<Message>('SendMessage', { conversationId, content });
  }

  /** "Bắn rồi quên": không cần chờ phản hồi, lỗi cũng bỏ qua. */
  notifyTyping(conversationId: string): void {
    this.connection.send('Typing', conversationId).catch(() => undefined);
  }

  private async connectWithRetry(): Promise<boolean> {
    for (let attempt = 0; !this.stopped; attempt++) {
      try {
        this.handlers.onStateChanged('connecting');
        await this.connection.start();
        this.handlers.onStateChanged('connected');
        return true;
      } catch {
        this.handlers.onStateChanged('disconnected');
        await delay(Math.min(MAX_RETRY_DELAY_MS, 1_000 * 2 ** attempt));
      }
    }
    return false;
  }
}
