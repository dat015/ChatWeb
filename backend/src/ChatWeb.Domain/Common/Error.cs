namespace ChatWeb.Domain.Common;

public enum ErrorType
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
}

/// <summary>
/// Lỗi nghiệp vụ "dự đoán được" (sai mật khẩu, không tìm thấy...).
/// Code dành cho máy (frontend có thể switch theo), Message dành cho người dùng.
/// </summary>
public sealed record Error(string Code, string Message, ErrorType Type)
{
    /// <summary>Lỗi theo từng field (chỉ dùng cho Validation).</summary>
    public IReadOnlyDictionary<string, string[]>? Details { get; init; }

    public static Error Validation(string code, string message, IReadOnlyDictionary<string, string[]>? details = null) =>
        new(code, message, ErrorType.Validation) { Details = details };

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
}
