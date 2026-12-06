import type { Conversation } from '../../../shared/api/types';
import { formatShortTime } from '../../../shared/utils/format';
import { Avatar } from '../../../shared/ui/Avatar';
import { Spinner } from '../../../shared/ui/Spinner';
import { useChat } from '../ChatContext';

function previewOf(conversation: Conversation, currentUserId: string): string {
  const message = conversation.lastMessage;
  if (!message) return 'Chưa có tin nhắn';

  const prefix = message.senderId === currentUserId ? 'Bạn: ' : '';
  return prefix + (message.isDeleted ? 'Tin nhắn đã được thu hồi' : (message.content ?? ''));
}

export function ConversationList() {
  const { state, currentUserId, actions } = useChat();

  if (!state.conversationsLoaded) return <Spinner />;

  if (state.conversations.length === 0) {
    return <p className="muted conversation-list__empty">Chưa có cuộc trò chuyện nào. Hãy tìm một người để bắt đầu.</p>;
  }

  return (
    <ul className="conversation-list">
      {state.conversations.map((conversation) => {
        const other = conversation.members.find((m) => m.id !== currentUserId);
        const isActive = conversation.id === state.activeConversationId;
        const hasUnread = conversation.unreadCount > 0;

        return (
          <li key={conversation.id}>
            <button
              type="button"
              className={`conversation-item ${isActive ? 'is-active' : ''} ${hasUnread ? 'has-unread' : ''}`}
              onClick={() => actions.selectConversation(conversation.id)}
            >
              <Avatar name={conversation.title} isOnline={other?.isOnline ?? false} />
              <span className="conversation-item__body">
                <span className="conversation-item__top">
                  <span className="conversation-item__title">{conversation.title}</span>
                  <span className="conversation-item__time">{formatShortTime(conversation.lastActivityAt)}</span>
                </span>
                <span className="conversation-item__bottom">
                  <span className="conversation-item__preview">{previewOf(conversation, currentUserId)}</span>
                  {hasUnread && (
                    <span className="badge" aria-label={`${conversation.unreadCount} tin chưa đọc`}>
                      {conversation.unreadCount > 99 ? '99+' : conversation.unreadCount}
                    </span>
                  )}
                </span>
              </span>
            </button>
          </li>
        );
      })}
    </ul>
  );
}
