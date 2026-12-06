import { Avatar } from '../../../shared/ui/Avatar';
import { useAuth } from '../../auth/AuthContext';
import { useChat } from '../ChatContext';
import type { ConnectionState } from '../chatHubClient';
import { ConversationList } from './ConversationList';
import { UserSearch } from './UserSearch';

const CONNECTION_LABELS: Record<Exclude<ConnectionState, 'connected'>, string> = {
  connecting: 'Đang kết nối...',
  reconnecting: 'Mất kết nối, đang kết nối lại...',
  disconnected: 'Không có kết nối tới máy chủ, đang thử lại...',
};

export function Sidebar() {
  const { user, logout } = useAuth();
  const { state } = useChat();

  return (
    <aside className="sidebar">
      <header className="sidebar__header">
        {user && <Avatar name={user.displayName} size="sm" />}
        <div className="sidebar__me">
          <strong>{user?.displayName}</strong>
          <span className="muted">@{user?.username}</span>
        </div>
        <button type="button" className="button button--ghost" onClick={() => void logout()}>
          Đăng xuất
        </button>
      </header>

      {state.connection !== 'connected' && (
        <div className={`connection-banner connection-banner--${state.connection}`} role="status">
          {CONNECTION_LABELS[state.connection]}
        </div>
      )}

      <UserSearch />
      <ConversationList />
    </aside>
  );
}
