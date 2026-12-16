using System;
using System.Collections.Generic;

namespace Homebrewed_Marketplace_Multitool.Models.Items
{
    public class BlackboardPost : Item
    {
        public override string Type => "Blackboard";
        public ulong OPId { get; set; }
        public byte[]? Content { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<BlackboardComment> Comments { get; } = new();

        // Constructor for new Blackboard Posts (that needs to be sent to the DB)
        public BlackboardPost(ulong id, string name, byte[]? content, ulong opid) : base(id, name)
        {
            Content = content;
            OPId = opid;
        }

        // Constructor for loading existing Blackboard Posts (that are already in the DB)
        public BlackboardPost(ulong id, string name, byte[]? content, ulong opid, DateTime createdat) : base(id, name)
        {
            Content = content;
            OPId = opid;
            CreatedAt = createdat;
        }
    }
}