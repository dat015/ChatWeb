import { useAuth } from '../../auth/AuthContext';
import { ChatProvider } from '../ChatProvider';
import { useChat } from '../ChatContext';
import { MessagePane } from './MessagePane';
import { Sidebar } from './Sidebar';

export function ChatPage() {
  const { user } = useAuth();
  if (!user) return null;

  return (
    <ChatProvider currentUserId={user.id}>
      <ChatLayout />
    </ChatProvider>
  );
}

function ChatLayout() {
  const { state } = useChat();
  const active = state.conversations.find((c) => c.id === state.activeConversationId) ?? null;

  return (
    <div className={`chat-layout ${active ? 'chat-layout--has-active' : ''}`}>
      <Sidebar />
      <main className="chat-main">
        {active ? (
          // key: đổi cuộc trò chuyện => component được tạo mới, không dính state (nội dung đang gõ, scroll) của cuộc cũ.
          <MessagePane key={active.id} conversation={active} />
        ) : (
          <div className="empty-state">
            <span className="empty-state__icon" aria-hidden="true">
              💬
            </span>
            <p>Chọn một cuộc trò chuyện hoặc tìm người để bắt đầu nhắn tin.</p>
          </div>
        )}
      </main>
    </div>
  );
}
