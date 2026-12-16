namespace Homebrewed_Marketplace_Multitool.Models.Items
{
    public class ShowcaseProgram : Item
    {
        public override string Type => "ShowcaseProgram";
        public ulong CreatorId { get; set; }
        public string CreatorName { get; set; }
        public string Description { get; set; }
        public byte[]? Content { get; set; }

        public ShowcaseProgram(ulong id, string name, byte[]? content, ulong ownerId, string description)
            : this(id, name, ownerId, $"User {ownerId}", description, content)
        {
        }

        public ShowcaseProgram(
            ulong id,
            string name,
            ulong creatorId,
            string creatorName,
            string description,
            byte[]? content = null) : base(id, name)
        {
            Content = content;
            CreatorId = creatorId;
            CreatorName = creatorName;
            Description = description;
        }
    }
}