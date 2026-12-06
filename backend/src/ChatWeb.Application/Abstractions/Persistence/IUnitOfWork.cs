namespace ChatWeb.Application.Abstractions.Persistence;

/// <summary>
/// Unit of Work: gom mọi thay đổi trong 1 use-case rồi lưu một lần (1 transaction).
/// Ví dụ gửi tin nhắn = thêm message + cập nhật last_message_at, hoặc cả hai, hoặc không gì cả.
/// </summary>
public interface IUnitOfWork
{
    /// <exception cref="UniqueConstraintViolationException">Khi vi phạm ràng buộc UNIQUE (race condition).</exception>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Lỗi trùng dữ liệu do 2 request chạy song song (vd: 2 người cùng đăng ký 1 username).
/// Kiểm tra "đã tồn tại chưa" trước khi insert là KHÔNG đủ; ràng buộc UNIQUE trong DB mới là chốt chặn cuối.
/// </summary>
public sealed class UniqueConstraintViolationException(string? constraintName, Exception innerException)
    : Exception($"Vi phạm ràng buộc UNIQUE '{constraintName}'.", innerException)
{
    public string? ConstraintName { get; } = constraintName;
}
