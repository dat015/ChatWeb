import { useCallback, useEffect, useLayoutEffect, useMemo, useReducer, useRef, type ReactNode } from 'react';
import { MESSAGE_PAGE_SIZE, chatApi } from './chatApi';
import { ChatContext, type ChatActions, type ChatContextValue } from './ChatContext';
import { ChatHubClient } from './chatHubClient';
import { chatReducer, initialChatState } from './chatReducer';

/** Không nhận "đang gõ" mới trong khoảng này thì ẩn chỉ báo. */
const TYPING_TIMEOUT_MS = 4_000;
/** Gửi "đang gõ" tối đa 1 lần / 3 giây, không phải mỗi phím bấm. */
const TYPING_THROTTLE_MS = 3_000;
/** Gộp nhiều lần "đã đọc" liên tiếp thành 1 request. */
const MARK_READ_DEBOUNCE_MS = 500;

/**
 * Container của màn hình chat: giữ state (qua reducer) và mọi side-effect
 * (gọi API, SignalR, timer). Component con chỉ đọc state và gọi actions.
 */
export function ChatProvider({ currentUserId, children }: { currentUserId: string; children: ReactNode }) {
  const [state, dispatch] = useReducer(chatReducer, initialChatState);

  // Callback của SignalR chạy bất đồng bộ: dùng ref để luôn đọc được state mới nhất.
  const stateRef = useRef(state);
  useLayoutEffect(() => {
    stateRef.current = state;
  });

  const hubRef = useRef<ChatHubClient | null>(null);
  const typingTimers = useRef(new Map<string, number>());
  const readTimers = useRef(new Map<string, number>());
  const lastTypingSentAt = useRef(new Map<string, number>());

  const loadConversations = useCallback(async () => {
    try {
      dispatch({ type: 'conversationsLoaded', conversations: await chatApi.getConversations() });
    } catch (error) {
      console.warn('Không tải được danh sách cuộc trò chuyện', error);
    }
  }, []);

  const loadLatestMessages = useCallback(async (conversationId: string, mode: 'replace' | 'merge') => {
    dispatch({ type: 'messagesLoading', conversationId });
    try {
      const messages = await chatApi.getMessages(conversationId);
      dispatch({ type: 'messagesLoaded', conversationId, messages, hasMore: messages.length === MESSAGE_PAGE_SIZE, mode });
    } catch {
      dispatch({ type: 'messagesFailed', conversationId });
    }
  }, []);

  const markRead = useCallback((conversationId: string) => {
    dispatch({ type: 'conversationRead', conversationId });

    const timers = readTimers.current;
    window.clearTimeout(timers.get(conversationId));
    timers.set(
      conversationId,
      window.setTimeout(() => {
        timers.delete(conversationId);
        chatApi.markRead(conversationId).catch(() => undefined);
      }, MARK_READ_DEBOUNCE_MS),
    );
  }, []);

  const stopTyping = useCallback((conversationId: string, userId: string) => {
    const key = `${conversationId}:${userId}`;
    window.clearTimeout(typingTimers.current.get(key));
    typingTimers.current.delete(key);
    dispatch({ type: 'typingStopped', conversationId, userId });
  }, []);

  useEffect(() => {
    const typing = typingTimers.current;
    const reads = readTimers.current;

    const hub = new ChatHubClient({
      onMessageReceived: (message) => {
        const { conversations, activeConversationId } = stateRef.current;
        dispatch({ type: 'messageReceived', message, currentUserId });
        if (message.senderId) stopTyping(message.conversationId, message.senderId);

        if (!conversations.some((c) => c.id === message.conversationId)) {
          // Người khác vừa mở cuộc trò chuyện mới với mình: tải lại danh sách.
          void loadConversations();
        } else if (message.conversationId === activeConversationId && message.senderId !== currentUserId) {
          markRead(message.conversationId);
        }
      },
      onMessageDeleted: (event) => dispatch({ type: 'messageDeleted', ...event }),
      onUserTyping: ({ conversationId, userId }) => {
        const key = `${conversationId}:${userId}`;
        window.clearTimeout(typing.get(key));
        typing.set(key, window.setTimeout(() => stopTyping(conversationId, userId), TYPING_TIMEOUT_MS));
        dispatch({ type: 'typingStarted', conversationId, userId });
      },
      onPresenceChanged: (event) => dispatch({ type: 'presenceChanged', ...event }),
      onStateChanged: (connectionState) => dispatch({ type: 'connectionChanged', state: connectionState }),
      onResynced: () => {
        // Trong lúc mất kết nối có thể đã lỡ tin nhắn: tải lại và gộp, không mất tin cũ đang hiển thị.
        void loadConversations();
        const activeId = stateRef.current.activeConversationId;
        if (activeId) void loadLatestMessages(activeId, 'merge');
      },
    });

    hubRef.current = hub;
    // Hoãn 1 nhịp: React StrictMode (dev) mount → unmount → mount ngay lập tức;
    // lần mount "nháp" bị hủy trước khi kịp mở kết nối, tránh lỗi "stopped during negotiation".
    const startTimer = window.setTimeout(() => void hub.start(), 0);
    void loadConversations();

    return () => {
      window.clearTimeout(startTimer);
      hubRef.current = null;
      void hub.stop();
      typing.forEach((timer) => window.clearTimeout(timer));
      reads.forEach((timer) => window.clearTimeout(timer));
    };
  }, [currentUserId, loadConversations, loadLatestMessages, markRead, stopTyping]);

  const actions = useMemo<ChatActions>(() => {
    const selectConversation = (conversationId: string | null) => {
      dispatch({ type: 'conversationSelected', conversationId });
      if (!conversationId) return;

      const { messages, conversations } = stateRef.current;
      if (!messages[conversationId]) void loadLatestMessages(conversationId, 'replace');

      const unread = conversations.find((c) => c.id === conversationId)?.unreadCount ?? 0;
      if (unread > 0) markRead(conversationId);
    };

    return {
      selectConversation,

      openDirectWith: async (userId) => {
        const conversation = await chatApi.openDirect(userId);
        dispatch({ type: 'conversationUpserted', conversation });
        selectConversation(conversation.id);
      },

      loadOlderMessages: async (conversationId) => {
        const page = stateRef.current.messages[conversationId];
        const oldest = page?.items[0];
        if (!page || page.loading || !page.hasMore || !oldest) return;

        dispatch({ type: 'messagesLoading', conversationId });
        try {
          const older = await chatApi.getMessages(conversationId, oldest.id);
          dispatch({
            type: 'messagesLoaded',
            conversationId,
            messages: older,
            hasMore: older.length === MESSAGE_PAGE_SIZE,
            mode: 'prepend',
          });
        } catch {
          dispatch({ type: 'messagesFailed', conversationId });
        }
      },

      sendMessage: async (conversationId, content) => {
        const hub = hubRef.current;
        if (!hub || stateRef.current.connection !== 'connected') {
          throw new Error('Mất kết nối tới máy chủ, đang thử kết nối lại...');
        }
        const saved = await hub.sendMessage(conversationId, content);
        dispatch({ type: 'messageReceived', message: saved, currentUserId });
        lastTypingSentAt.current.delete(conversationId);
      },

      deleteMessage: async (conversationId, messageId) => {
        await chatApi.deleteMessage(messageId);
        dispatch({ type: 'messageDeleted', conversationId, messageId });
      },

      notifyTyping: (conversationId) => {
        const now = Date.now();
        const last = lastTypingSentAt.current.get(conversationId) ?? 0;
        if (now - last < TYPING_THROTTLE_MS) return;
        lastTypingSentAt.current.set(conversationId, now);
        hubRef.current?.notifyTyping(conversationId);
      },
    };
  }, [currentUserId, loadLatestMessages, markRead]);

  const value = useMemo<ChatContextValue>(() => ({ state, currentUserId, actions }), [state, currentUserId, actions]);

  return <ChatContext.Provider value={value}>{children}</ChatContext.Provider>;
}
