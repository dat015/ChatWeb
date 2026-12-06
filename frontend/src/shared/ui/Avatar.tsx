interface AvatarProps {
  name: string;
  isOnline?: boolean;
  size?: 'sm' | 'md';
}

const PALETTE = ['#2563eb', '#7c3aed', '#db2777', '#ea580c', '#16a34a', '#0891b2', '#4f46e5', '#be123c'];

function initialsOf(name: string): string {
  const words = name.trim().split(/\s+/).filter(Boolean);
  const first = words[0]?.[0] ?? '?';
  const last = words.length > 1 ? (words[words.length - 1]?.[0] ?? '') : '';
  return (first + last).toUpperCase();
}

/** Cùng một tên luôn ra cùng một màu. */
function colorOf(name: string): string {
  let hash = 0;
  for (const char of name) hash = (hash * 31 + char.charCodeAt(0)) | 0;
  return PALETTE[Math.abs(hash) % PALETTE.length] ?? '#2563eb';
}

export function Avatar({ name, isOnline, size = 'md' }: AvatarProps) {
  return (
    <span className={`avatar avatar--${size}`} style={{ backgroundColor: colorOf(name) }} aria-hidden="true">
      {initialsOf(name)}
      {isOnline !== undefined && <span className={`avatar__status ${isOnline ? 'is-online' : ''}`} />}
    </span>
  );
}
