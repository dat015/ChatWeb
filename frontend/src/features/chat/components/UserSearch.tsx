import { useEffect, useState } from 'react';
import { getErrorMessage } from '../../../shared/api/apiError';
import type { UserSummary } from '../../../shared/api/types';
import { useDebouncedValue } from '../../../shared/hooks/useDebouncedValue';
import { Avatar } from '../../../shared/ui/Avatar';
import { chatApi } from '../chatApi';
import { useChat } from '../ChatContext';

type SearchStatus = 'idle' | 'loading' | 'error';

export function UserSearch() {
  const { actions } = useChat();
  const [term, setTerm] = useState('');
  const [results, setResults] = useState<UserSummary[]>([]);
  const [status, setStatus] = useState<SearchStatus>('idle');
  const [error, setError] = useState<string | null>(null);
  const debouncedTerm = useDebouncedValue(term.trim(), 300);

  useEffect(() => {
    if (!debouncedTerm) {
      setResults([]);
      setStatus('idle');
      return;
    }

    // Hủy request cũ khi người dùng gõ tiếp: tránh kết quả của "ng" (về chậm) đè lên kết quả của "nguyen".
    const controller = new AbortController();
    setStatus('loading');
    chatApi
      .searchUsers(debouncedTerm, controller.signal)
      .then((users) => {
        setResults(users);
        setStatus('idle');
      })
      .catch(() => {
        if (!controller.signal.aborted) setStatus('error');
      });

    return () => controller.abort();
  }, [debouncedTerm]);

  const startChat = async (user: UserSummary) => {
    setError(null);
    try {
      await actions.openDirectWith(user.id);
      setTerm('');
    } catch (e) {
      setError(getErrorMessage(e));
    }
  };

  return (
    <div className="user-search">
      <input
        type="search"
        className="input"
        placeholder="Tìm người theo tên hoặc username..."
        value={term}
        onChange={(event) => setTerm(event.target.value)}
        aria-label="Tìm người dùng"
      />

      {debouncedTerm && (
        <ul className="user-search__results">
          {status === 'loading' && <li className="muted user-search__hint">Đang tìm...</li>}
          {status === 'error' && <li className="user-search__hint text-error">Không tìm được, thử lại sau.</li>}
          {status === 'idle' && results.length === 0 && (
            <li className="muted user-search__hint">Không tìm thấy ai phù hợp.</li>
          )}
          {results.map((user) => (
            <li key={user.id}>
              <button type="button" className="user-search__item" onClick={() => void startChat(user)}>
                <Avatar name={user.displayName} isOnline={user.isOnline} size="sm" />
                <span className="user-search__name">
                  <strong>{user.displayName}</strong>
                  <span className="muted">@{user.username}</span>
                </span>
              </button>
            </li>
          ))}
        </ul>
      )}
      {error && <p className="text-error user-search__hint">{error}</p>}
    </div>
  );
}
