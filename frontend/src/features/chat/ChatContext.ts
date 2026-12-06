import { createContext, useContext } from 'react';
import type { ChatState } from './chatReducer';

export interface ChatActions {
  selectConversation: (conversationId: string | null) => void;
  openDirectWith: (userId: string) => Promise<void>;
  loadOlderMessages: (conversationId: string) => Promise<void>;
  sendMessage: (conversationId: string, content: string) => Promise<void>;
  deleteMessage: (conversationId: string, messageId: number) => Promise<void>;
  notifyTyping: (conversationId: string) => void;
}

export interface ChatContextValue {
  state: ChatState;
  currentUserId: string;
  actions: ChatActions;
}

export const ChatContext = createContext<ChatContextValue | null>(null);

export function useChat(): ChatContextValue {
  const context = useContext(ChatContext);
  if (!context) throw new Error('useChat phải được dùng bên trong <ChatProvider>.');
  return context;
}
