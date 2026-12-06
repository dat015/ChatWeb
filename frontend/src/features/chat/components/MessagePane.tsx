import type { Conversation } from '../../../shared/api/types';
import { formatPresence } from '../../../shared/utils/format';
import { Avatar } from '../../../shared/ui/Avatar';
import { useChat } from '../ChatContext';
import { MessageComposer } from './MessageComposer';
import { MessageList } from './MessageList';

export function MessagePane({ conversation }: { conversation: Conversation }) {
  const { state, currentUserId, actions } = useChat();
  const page = state.messages[conversation.id];
  const other = conversation.members.find((m) => m.id !== currentUserId);

  const typingNames = (state.typing[conversation.id] ?? [])
    .map((userId) => conversation.members.find((m) => m.id === userId)?.displayName)
    .filter((name): name is string => Boolean(name));

  return (
    <section className="message-pane">
      <header className="message-pane__header">
        <button
          type="button"
          className="button button--ghost message-pane__back"
          onClick={() => actions.selectConversation(null)}
          aria-label="Quay lại danh sách"
        >
          ←
        </button>
        <Avatar name={conversation.title} isOnline={other?.isOnline ?? false} />
        <div>
          <h2 className="message-pane__title">{conversation.title}</h2>
          {other && <span className="muted">{formatPresence(other.isOnline, other.lastSeenAt)}</span>}
        </div>
      </header>

      <MessageList conversation={conversation} page={page} />

      <div className="typing-indicator" aria-live="polite">
        {typingNames.length > 0 && `${typingNames.join(', ')} đang nhập...`}
      </div>

      <MessageComposer conversationId={conversation.id} />
    </section>
  );
}
