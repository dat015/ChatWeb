using ChatWeb.Domain.Messages;
using FluentValidation;

namespace ChatWeb.Application.Messages;

/// <summary>Content = null khi tin đã bị thu hồi: không bao giờ gửi nội dung đã xóa về client.</summary>
public sealed record MessageDto(
    long Id,
    Guid ConversationId,
    Guid? SenderId,
    MessageType Type,
    string? Content,
    bool IsDeleted,
    DateTimeOffset CreatedAt)
{
    public static MessageDto From(Message message) =>
        new(
            message.Id,
            message.ConversationId,
            message.SenderId,
            message.Type,
            message.IsDeleted ? null : message.Content,
            message.IsDeleted,
            message.CreatedAt);
}

public sealed record SendMessageRequest(Guid ConversationId, string Content);

public sealed class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(x => x.ConversationId).NotEmpty();
        RuleFor(x => x.Content)
            .Must(content => !string.IsNullOrWhiteSpace(content)).WithMessage("Tin nhắn không được để trống.")
            .Must(content => content is null || content.Trim().Length <= Message.MaxContentLength)
            .WithMessage($"Tin nhắn tối đa {Message.MaxContentLength} ký tự.");
    }
}
