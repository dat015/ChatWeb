using System.Text.Json;
using ChatWeb.Domain.Common;
using FluentValidation;

namespace ChatWeb.Application.Common;

public static class ValidatorExtensions
{
    /// <summary>Chạy validator, trả về Error (kèm lỗi từng field) hoặc null nếu hợp lệ.</summary>
    public static async Task<Error?> ValidateToErrorAsync<T>(this IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        if (result.IsValid)
        {
            return null;
        }

        // Tên field dạng camelCase để frontend gắn lỗi đúng ô input.
        var details = result.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        return Error.Validation("validation_failed", "Dữ liệu không hợp lệ.", details);
    }
}
