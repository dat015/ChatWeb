namespace ChatWeb.Domain.Conversations;

public enum ConversationType : short
{
    Direct = 1,
    Group = 2,
}

public enum MemberRole : short
{
    Member = 0,
    Admin = 1,
    Owner = 2,
}
