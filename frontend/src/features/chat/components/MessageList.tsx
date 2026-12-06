import { useLayoutEffect, useRef } from 'react';
import { getErrorMessage } from '../../../shared/api/apiError';
import type { Conversation, Message } from '../../../shared/api/types';
import { formatMessageTime } from '../../../shared/utils/format';
import { Spinner } from '../../../shared/ui/Spinner';
import { useChat } from '../ChatContext';
import type { MessagePage } from '../chatReducer';

/** Đang cách đáy ít hơn ngưỡng này thì coi như đang xem tin mới nhất => tự cuộn khi có tin mới. */
const STICK_TO_BOTTOM_THRESHOLD_PX = 120;

interface MessageListProps {
  conversation: Conversation;
  page: MessagePage | undefined;
}

export function MessageList({ conversation, page }: MessageListProps) {
  const { currentUserId, actions } = useChat();
  const messages = page?.items ?? [];
  const scrollerRef = useRef<HTMLDivElement>(null);
  const previous = useRef({ firstId: 0, lastId: 0, scrollHeight: 0 });

  // Giữ vị trí cuộn hợp lý (chạy trước khi trình duyệt vẽ để không bị giật):
  // - Tải tin CŨ hơn (thêm lên đầu): giữ nguyên đoạn đang đọc.
  // - Có tin MỚI: chỉ tự cuộn xuống nếu đang ở gần cuối hoặc là tin của chính mình.
  useLayoutEffect(() => {
    const scroller = scrollerRef.current;
    if (!scroller) return;

    const firstId = messages[0]?.id ?? 0;
    const lastId = messages[messages.length - 1]?.id ?? 0;
    const prev = previous.current;

    if (prev.lastId === 0) {
      scroller.scrollTop = scroller.scrollHeight;
    } else if (firstId !== prev.firstId && lastId === prev.lastId) {
      scroller.scrollTop += scroller.scrollHeight - prev.scrollHeight;
    } else if (lastId !== prev.lastId) {
      const distanceFromBottom = prev.scrollHeight - scroller.scrollTop - scroller.clientHeight;
      const isMine = messages[messages.length - 1]?.senderId === currentUserId;
      if (isMine || distanceFromBottom < STICK_TO_BOTTOM_THRESHOLD_PX) {
        scroller.scrollTop = scroller.scrollHeight;
      }
    }

    previous.current = { firstId, lastId, scrollHeight: scroller.scrollHeight };
  }, [messages, currentUserId]);

  const handleDelete = async (message: Message) => {
    if (!window.confirm('Thu hồi tin nhắn này? Người nhận sẽ không còn xem được nội dung.')) return;
    try {
      await actions.deleteMessage(conversation.id, message.id);
    } catch (error) {
      window.alert(getErrorMessage(error));
    }
  };

  const senderName = (senderId: string | null) =>
    conversation.members.find((m) => m.id === senderId)?.displayName ?? 'Người dùng';

  return (
    <div className="message-list" ref={scrollerRef}>
      {page?.hasMore && messages.length > 0 && (
        <button
          type="button"
          className="button button--ghost message-list__more"
          disabled={page.loading}
          onClick={() => void actions.loadOlderMessages(conversation.id)}
        >
          {page.loading ? 'Đang tải...' : 'Xem tin nhắn cũ hơn'}
        </button>
      )}

      {!page || (page.loading && messages.length === 0) ? (
        <Spinner />
      ) : messages.length === 0 ? (
        <p className="muted message-list__empty">Hãy gửi lời chào đầu tiên 👋</p>
      ) : (
        messages.map((message, index) => {
          const isMine = message.senderId === currentUserId;
          const startsGroup = messages[index - 1]?.senderId !== message.senderId;

          return (
            <div
              key={message.id}
              className={`message ${isMine ? 'message--mine' : ''} ${startsGroup ? 'message--group-start' : ''}`}
            >
              {startsGroup && !isMine && conversation.type === 'group' && (
                <span className="message__sender">{senderName(message.senderId)}</span>
              )}
              <div className="message__row">
                <div className={`message__bubble ${message.isDeleted ? 'message__bubble--deleted' : ''}`}>
                  {message.isDeleted ? 'Tin nhắn đã được thu hồi' : message.content}
                  <time className="message__time" dateTime={message.createdAt}>
                    {formatMessageTime(message.createdAt)}
                  </time>
                </div>
                {isMine && !message.isDeleted && (
                  <button
                    type="button"
                    className="message__action"
                    onClick={() => void handleDelete(message)}
                    title="Thu hồi tin nhắn"
                  >
                    Thu hồi
                  </button>
                )}
              </div>
            </div>
          );
        })
      )}
    </div>
  );
}
