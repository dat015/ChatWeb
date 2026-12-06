using ChatWeb.Domain.Common;

namespace ChatWeb.Domain.Messages;

public static class MessageErrors
{
    public static readonly Error NotFound =
        Error.NotFound("message.not_found", "Không tìm thấy tin nhắn.");

    public static readonly Error NotSender =
        Error.Forbidden("message.not_sender", "Bạn chỉ có thể thu hồi tin nhắn của chính mình.");
}
