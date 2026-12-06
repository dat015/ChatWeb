const timeFormatter = new Intl.DateTimeFormat('vi-VN', { hour: '2-digit', minute: '2-digit' });
const dateFormatter = new Intl.DateTimeFormat('vi-VN', { day: '2-digit', month: '2-digit' });

function isSameDay(a: Date, b: Date): boolean {
  return a.toDateString() === b.toDateString();
}

/** "14:05" nếu là hôm nay, "03/12" nếu là ngày khác. */
export function formatShortTime(iso: string): string {
  const date = new Date(iso);
  return isSameDay(date, new Date()) ? timeFormatter.format(date) : dateFormatter.format(date);
}

export function formatMessageTime(iso: string): string {
  const date = new Date(iso);
  const time = timeFormatter.format(date);
  return isSameDay(date, new Date()) ? time : `${dateFormatter.format(date)} ${time}`;
}

export function formatPresence(isOnline: boolean, lastSeenAt: string | null): string {
  if (isOnline) return 'Đang hoạt động';
  if (!lastSeenAt) return 'Không hoạt động';

  const minutes = Math.floor((Date.now() - Date.parse(lastSeenAt)) / 60_000);
  if (minutes < 1) return 'Vừa mới hoạt động';
  if (minutes < 60) return `Hoạt động ${minutes} phút trước`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `Hoạt động ${hours} giờ trước`;
  return `Hoạt động ${Math.floor(hours / 24)} ngày trước`;
}
