namespace Homebrewed_Marketplace_Multitool.Models.Items;

public sealed class BlackboardComment : Item
{
    public override string Type => "BlackboardComment";
    public ulong BlackboardPostId { get; }
    public ulong UserId { get; }
    public string Content { get; }
    public string Username { get; }
    public string DisplayName { get; }
    public bool IsOriginalPoster { get; }
    public string AuthorLabel =>
        $"{DisplayName} (@{Username}){(IsOriginalPoster ? " [OP]" : string.Empty)}";

    public BlackboardComment(
        ulong id,
        ulong blackboardPostId,
        ulong userId,
        string content,
        string username,
        string displayName,
        bool isOriginalPoster)
        : base(id, content)
    {
        BlackboardPostId = blackboardPostId;
        UserId = userId;
        Content = content;
        Username = username;
        DisplayName = displayName;
        IsOriginalPoster = isOriginalPoster;
    }
}
