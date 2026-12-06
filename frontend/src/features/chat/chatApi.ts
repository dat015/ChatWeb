import { http } from '../../shared/api/httpClient';
import type { Conversation, Message, UserSummary } from '../../shared/api/types';

export const MESSAGE_PAGE_SIZE = 30;

export const chatApi = {
  getConversations: () => http.get<Conversation[]>('/api/conversations'),

  openDirect: (userId: string) => http.post<Conversation>('/api/conversations/direct', { userId }),

  /** `before` = id tin cũ nhất đang có; bỏ trống để lấy trang mới nhất. */
  getMessages: (conversationId: string, before?: number) => {
    const params = new URLSearchParams({ limit: String(MESSAGE_PAGE_SIZE) });
    if (before !== undefined) params.set('before', String(before));
    return http.get<Message[]>(`/api/conversations/${conversationId}/messages?${params}`);
  },

  markRead: (conversationId: string) => http.post<void>(`/api/conversations/${conversationId}/read`),

  deleteMessage: (messageId: number) => http.delete(`/api/messages/${messageId}`),

  searchUsers: (term: string, signal?: AbortSignal) =>
    http.get<UserSummary[]>(`/api/users/search?q=${encodeURIComponent(term)}`, { signal }),
};
