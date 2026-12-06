using ChatWeb.Application.Abstractions.Persistence;
using ChatWeb.Application.Abstractions.Queries;
using ChatWeb.Application.Abstractions.Realtime;
using ChatWeb.Application.Common;
using ChatWeb.Application.Conversations;
using ChatWeb.Domain.Common;
using ChatWeb.Domain.Messages;
using FluentValidation;

namespace ChatWeb.Application.Messages;

public sealed class MessageService(
    IConversationRepository conversations,
    IMessageRepository messages,
    IChatQueries queries,
    IUnitOfWork unitOfWork,
    IChatNotifier notifier,
    IValidator<SendMessageRequest> sendValidator,
    TimeProvider time)
{
    public const int DefaultPageSize = 30;
    public const int MaxPageSize = 100;

    public async Task<Result<IReadOnlyList<MessageDto>>> GetHistoryAsync(
        Guid userId, Guid conversationId, long? beforeId, int? limit, CancellationToken ct)
    {
        if (!await conversations.IsMemberAsync(conversationId, userId, ct))
        {
            return ConversationErrors.NotFound;
        }

        var pageSize = Math.Clamp(limit ?? DefaultPageSize, 1, MaxPageSize);
        var page = await queries.GetMessagesAsync(conversationId, beforeId, pageSize, ct);
        return Result<IReadOnlyList<MessageDto>>.Success(page);
    }

    public async Task<Result<MessageDto>> SendAsync(Guid senderId, SendMessageRequest request, CancellationToken ct)
    {
        if (await sendValidator.ValidateToErrorAsync(request, ct) is { } validationError)
        {
            return validationError;
        }

        var conversation = await conversations.FindWithMembersAsync(request.ConversationId, ct);
        if (conversation is null || !conversation.HasMember(senderId))
        {
            return ConversationErrors.NotFound;
        }

        var now = time.GetUtcNow();
        var message = Message.CreateText(conversation.Id, senderId, request.Content, now);
        messages.Add(message);
        conversation.RecordMessage(now);

        // Một lần lưu = một transaction: có tin nhắn thì chắc chắn có last_message_at mới.
        await unitOfWork.SaveChangesAsync(ct);

        var dto = MessageDto.From(message);

        // Gửi cho TẤT CẢ thành viên, kể cả người gửi: các tab/thiết bị khác của họ cũng cần thấy tin.
        // Tab đang gửi nhận được 2 lần (ack + broadcast), frontend bỏ trùng theo Id.
        await notifier.MessageCreatedAsync(conversation.GetMemberIds(), dto);
        return dto;
    }

    public async Task<Result> DeleteAsync(Guid userId, long messageId, CancellationToken ct)
    {
        var message = await messages.FindByIdAsync(messageId, ct);
        if (message is null)
        {
            return MessageErrors.NotFound;
        }

        var deleted = message.Delete(userId, time.GetUtcNow());
        if (deleted.IsFailure)
        {
            return deleted;
        }

        await unitOfWork.SaveChangesAsync(ct);

        var memberIds = await conversations.GetMemberIdsAsync(message.ConversationId, ct);
        await notifier.MessageDeletedAsync(memberIds, new MessageDeletedEvent(message.ConversationId, message.Id));
        return Result.Success();
    }
}
