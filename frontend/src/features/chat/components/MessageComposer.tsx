import { useRef, useState, type FormEvent, type KeyboardEvent } from 'react';
import { getErrorMessage } from '../../../shared/api/apiError';
import { useChat } from '../ChatContext';

const MAX_LENGTH = 4000;
const SHOW_COUNTER_FROM = 3500;

export function MessageComposer({ conversationId }: { conversationId: string }) {
  const { state, actions } = useChat();
  const [text, setText] = useState('');
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const inputRef = useRef<HTMLTextAreaElement>(null);

  const isConnected = state.connection === 'connected';
  const canSend = isConnected && !sending && text.trim().length > 0 && text.length <= MAX_LENGTH;

  const send = async () => {
    const content = text.trim();
    if (!canSend) return;

    setSending(true);
    setError(null);
    setText('');
    try {
      await actions.sendMessage(conversationId, content);
    } catch (e) {
      // Gửi lỗi thì trả lại nội dung để người dùng không phải gõ lại.
      setText((current) => current || content);
      setError(getErrorMessage(e));
    } finally {
      setSending(false);
      inputRef.current?.focus();
    }
  };

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault();
    void send();
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    // isComposing: đang gõ dấu tiếng Việt (Unikey/IME) thì Enter là để chốt chữ, không phải để gửi.
    if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) {
      event.preventDefault();
      void send();
    }
  };

  return (
    <form className="composer" onSubmit={handleSubmit}>
      {error && <p className="composer__error text-error">{error}</p>}
      <div className="composer__row">
        <textarea
          ref={inputRef}
          className="input composer__input"
          rows={1}
          placeholder={isConnected ? 'Nhập tin nhắn... (Enter để gửi, Shift+Enter xuống dòng)' : 'Đang kết nối...'}
          value={text}
          maxLength={MAX_LENGTH}
          autoFocus
          onChange={(event) => {
            setText(event.target.value);
            if (event.target.value.trim()) actions.notifyTyping(conversationId);
          }}
          onKeyDown={handleKeyDown}
        />
        <button type="submit" className="button button--primary" disabled={!canSend}>
          {sending ? 'Đang gửi...' : 'Gửi'}
        </button>
      </div>
      {text.length >= SHOW_COUNTER_FROM && (
        <span className="composer__counter muted">
          {text.length}/{MAX_LENGTH}
        </span>
      )}
    </form>
  );
}
