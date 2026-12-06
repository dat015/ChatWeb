import type { Conversation, Message, PresenceChangedEvent } from '../../shared/api/types';
import type { ConnectionState } from './chatHubClient';

/*
 * Reducer pattern: toàn bộ thay đổi state của màn hình chat đi qua 1 hàm thuần (pure function).
 * Dễ test, dễ debug (mỗi thay đổi là 1 action có tên), không có side-effect lẫn vào.
 */

export interface MessagePage {
  items: Message[];
  hasMore: boolean;
  loading: boolean;
}

export interface ChatState {
  conversations: Conversation[];
  conversationsLoaded: boolean;
  activeConversationId: string | null;
  messages: Record<string, MessagePage>;
  /** conversationId -> danh sách userId đang gõ */
  typing: Record<string, string[]>;
  connection: ConnectionState;
}

export type ChatAction =
  | { type: 'conversationsLoaded'; conversations: Conversation[] }
  | { type: 'conversationUpserted'; conversation: Conversation }
  | { type: 'conversationSelected'; conversationId: string | null }
  | { type: 'conversationRead'; conversationId: string }
  | { type: 'messagesLoading'; conversationId: string }
  | { type: 'messagesFailed'; conversationId: string }
  | {
      type: 'messagesLoaded';
      conversationId: string;
      messages: Message[];
      hasMore: boolean;
      /** prepend: tải trang cũ hơn; merge: đồng bộ lại sau khi mất kết nối */
      mode: 'replace' | 'prepend' | 'merge';
    }
  | { type: 'messageReceived'; message: Message; currentUserId: string }
  | { type: 'messageDeleted'; conversationId: string; messageId: number }
  | { type: 'typingStarted'; conversationId: string; userId: string }
  | { type: 'typingStopped'; conversationId: string; userId: string }
  | ({ type: 'presenceChanged' } & PresenceChangedEvent)
  | { type: 'connectionChanged'; state: ConnectionState };

export const initialChatState: ChatState = {
  conversations: [],
  conversationsLoaded: false,
  activeConversationId: null,
  messages: {},
  typing: {},
  connection: 'connecting',
};

const emptyPage: MessagePage = { items: [], hasMore: true, loading: false };

export function chatReducer(state: ChatState, action: ChatAction): ChatState {
  switch (action.type) {
    case 'conversationsLoaded':
      return { ...state, conversations: sortByActivity(action.conversations), conversationsLoaded: true };

    case 'conversationUpserted':
      return {
        ...state,
        conversations: sortByActivity([
          action.conversation,
          ...state.conversations.filter((c) => c.id !== action.conversation.id),
        ]),
      };

    case 'conversationSelected':
      return { ...state, activeConversationId: action.conversationId };

    case 'conversationRead':
      return updateConversation(state, action.conversationId, (c) => ({ ...c, unreadCount: 0 }));

    case 'messagesLoading':
      return updatePage(state, action.conversationId, (page) => ({ ...page, loading: true }));

    case 'messagesFailed':
      return updatePage(state, action.conversationId, (page) => ({ ...page, loading: false }));

    case 'messagesLoaded':
      return updatePage(state, action.conversationId, (page) => ({
        items: action.mode === 'replace' ? action.messages : mergeMessages(page.items, action.messages),
        // Khi merge (đồng bộ lại) giữ nguyên hasMore cũ: trang mới nhất không nói gì về tin cũ hơn.
        hasMore: action.mode === 'merge' ? page.hasMore : action.hasMore,
        loading: false,
      }));

    case 'messageReceived':
      return receiveMessage(state, action.message, action.currentUserId);

    case 'messageDeleted': {
      const markDeleted = (m: Message): Message =>
        m.id === action.messageId ? { ...m, isDeleted: true, content: null } : m;
      const withPage = state.messages[action.conversationId]
        ? updatePage(state, action.conversationId, (page) => ({ ...page, items: page.items.map(markDeleted) }))
        : state;
      return updateConversation(withPage, action.conversationId, (c) => ({
        ...c,
        lastMessage: c.lastMessage ? markDeleted(c.lastMessage) : null,
      }));
    }

    case 'typingStarted': {
      const current = state.typing[action.conversationId] ?? [];
      if (current.includes(action.userId)) return state;
      return { ...state, typing: { ...state.typing, [action.conversationId]: [...current, action.userId] } };
    }

    case 'typingStopped':
      return removeTyping(state, action.conversationId, action.userId);

    case 'presenceChanged':
      return {
        ...state,
        conversations: state.conversations.map((c) =>
          c.members.some((m) => m.id === action.userId)
            ? {
                ...c,
                members: c.members.map((m) =>
                  m.id === action.userId ? { ...m, isOnline: action.isOnline, lastSeenAt: action.lastSeenAt ?? m.lastSeenAt } : m,
                ),
              }
            : c,
        ),
      };

    case 'connectionChanged':
      return state.connection === action.state ? state : { ...state, connection: action.state };
  }
}

function receiveMessage(state: ChatState, message: Message, currentUserId: string): ChatState {
  const conversation = state.conversations.find((c) => c.id === message.conversationId);

  // Tin có thể tới 2 lần (ack của lệnh gửi + broadcast) => so Id để không đếm trùng.
  const isNewer = !conversation?.lastMessage || message.id > conversation.lastMessage.id;
  const isUnread =
    isNewer && message.senderId !== currentUserId && message.conversationId !== state.activeConversationId;

  let next = state;
  if (state.messages[message.conversationId]) {
    next = updatePage(next, message.conversationId, (page) => ({ ...page, items: mergeMessages(page.items, [message]) }));
  }

  if (conversation && isNewer) {
    next = {
      ...next,
      conversations: sortByActivity(
        next.conversations.map((c) =>
          c.id === message.conversationId
            ? {
                ...c,
                lastMessage: message,
                lastActivityAt: message.createdAt,
                unreadCount: c.unreadCount + (isUnread ? 1 : 0),
              }
            : c,
        ),
      ),
    };
  }

  // Người gửi tin xong thì không còn "đang gõ".
  return message.senderId ? removeTyping(next, message.conversationId, message.senderId) : next;
}

/** Gộp theo Id (bỏ trùng), luôn sắp xếp cũ → mới. */
function mergeMessages(existing: Message[], incoming: Message[]): Message[] {
  const byId = new Map(existing.map((m) => [m.id, m]));
  incoming.forEach((m) => byId.set(m.id, m));
  return [...byId.values()].sort((a, b) => a.id - b.id);
}

function sortByActivity(conversations: Conversation[]): Conversation[] {
  return [...conversations].sort((a, b) => Date.parse(b.lastActivityAt) - Date.parse(a.lastActivityAt));
}

function updateConversation(
  state: ChatState,
  conversationId: string,
  update: (conversation: Conversation) => Conversation,
): ChatState {
  return { ...state, conversations: state.conversations.map((c) => (c.id === conversationId ? update(c) : c)) };
}

function updatePage(state: ChatState, conversationId: string, update: (page: MessagePage) => MessagePage): ChatState {
  return {
    ...state,
    messages: { ...state.messages, [conversationId]: update(state.messages[conversationId] ?? emptyPage) },
  };
}

function removeTyping(state: ChatState, conversationId: string, userId: string): ChatState {
  const current = state.typing[conversationId];
  if (!current?.includes(userId)) return state;
  return { ...state, typing: { ...state.typing, [conversationId]: current.filter((id) => id !== userId) } };
}
