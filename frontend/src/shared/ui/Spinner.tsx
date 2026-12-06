export function Spinner({ label = 'Đang tải...' }: { label?: string }) {
  return (
    <div className="spinner" role="status">
      <span className="spinner__circle" />
      <span className="visually-hidden">{label}</span>
    </div>
  );
}

export function FullPageSpinner() {
  return (
    <div className="full-page-center">
      <Spinner />
    </div>
  );
}
