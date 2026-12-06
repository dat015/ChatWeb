import { useEffect, useState } from 'react';

/** Chỉ cập nhật giá trị khi người dùng ngừng gõ một khoảng `delayMs`: tránh gọi API mỗi phím bấm. */
export function useDebouncedValue<T>(value: T, delayMs: number): T {
  const [debounced, setDebounced] = useState(value);

  useEffect(() => {
    const timer = window.setTimeout(() => setDebounced(value), delayMs);
    return () => window.clearTimeout(timer);
  }, [value, delayMs]);

  return debounced;
}
