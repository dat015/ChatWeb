namespace ChatWeb.Domain.Common;

/// <summary>
/// Ném ra khi một bất biến (invariant) của entity bị vi phạm.
/// Bình thường tầng Application đã validate trước nên lỗi này chỉ xuất hiện khi có bug.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
