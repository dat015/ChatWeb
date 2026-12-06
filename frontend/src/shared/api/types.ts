// Kiểu dữ liệu khớp 1-1 với DTO của backend (ChatWeb.Application).

export type ConversationType = 'direct' | 'group';
export type MessageType = 'text' | 'system';

export interface CurrentUser {
  id: string;
  username: string;
  email: string;
  displayName: string;
  avatarUrl: string | null;
}

export interface UserSummary {
  id: string;
  username: string;
  displayName: string;
  avatarUrl: string | null;
  isOnline: boolean;
  lastSeenAt: string | null;
}

export interface Message {
  id: number;
  conversationId: string;
  senderId: string | null;
  type: MessageType;
  /** null khi tin đã bị thu hồi. */
  content: string | null;
  isDeleted: boolean;
  createdAt: string;
}

export interface Conversation {
  id: string;
  type: ConversationType;
  title: string;
  members: UserSummary[];
  lastMessage: Message | null;
  unreadCount: number;
  lastActivityAt: string;
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
  user: CurrentUser;
}

export interface LoginRequest {
  usernameOrEmail: string;
  password: string;
}

export interface RegisterRequest {
  username: string;
  email: string;
  password: string;
  displayName: string;
}

// Sự kiện realtime từ SignalR hub
export interface TypingEvent {
  conversationId: string;
  userId: string;
}

export interface MessageDeletedEvent {
  conversationId: string;
  messageId: number;
}

export interface PresenceChangedEvent {
  userId: string;
  isOnline: boolean;
  lastSeenAt: string | null;
}
