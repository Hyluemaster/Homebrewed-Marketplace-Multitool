using System;

namespace Homebrewed_Marketplace_Multitool.Models.Items
{
    public class SerialMessage : Item
    {
        public override string Type => "SerialMessage";
        public ulong Sender_UserID {get; set; }
        public string Displayname { get; set; } = "";
        public string Username { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime SentAt { get; set; }
        public string FormattedText => $"{Displayname} (@{Username}): {Message}";

        // Constructor for new Serial Messages (that needs to be sent to the DB)
        public SerialMessage(ulong userID, string message) : base(0, string.Empty)
        {
            Sender_UserID = userID;
            Message = message;
        }

        // Constructor for loading existing Serial Messages (that are already in the DB)
        public SerialMessage(ulong id, ulong userID, string displayname, string message, DateTime sentAt)
            : this(id, userID, displayname, displayname, message, sentAt)
        {
        }

        public SerialMessage(
            ulong id,
            ulong userID,
            string displayname,
            string username,
            string message,
            DateTime sentAt) : base(id, string.Empty)
        {
            Sender_UserID = userID;
            Displayname = displayname;
            Username = username;
            Message = message;
            SentAt = sentAt;
        }
    }

    public class GroupMessage : SerialMessage
    {
        public override string Type => "GroupMessage";
        public ulong Recipient_GroupID { get; set; }

        // Constructor for new Group Messages (that needs to be sent to the DB) (NOT IMPLEMENTED YET!)
        public GroupMessage(ulong senderUserID, ulong recipientGroupID, string username, string message) : 
            base(senderUserID, message)
        { Recipient_GroupID = recipientGroupID; }

        // Constructor for loading existing Group Messages (that are already in the DB) (NOT IMPLEMENTED YET!)
        public GroupMessage(ulong id, ulong senderUserID, ulong recipientGroupID, string username, string message, DateTime sentAt) : base(id, senderUserID, username, message, sentAt)
        {
            Recipient_GroupID = recipientGroupID;
            SentAt = sentAt;
        }
    }

    public class PrivateMessage : SerialMessage
    {
        public override string Type => "PrivateMessage";
        public ulong Recipient_UserID { get; set; }

        // Constructor for new Private Messages (that needs to be sent to the DB) (NOT IMPLEMENTED YET!)
        public PrivateMessage(ulong senderUserID, ulong recipientUserID, string message) : base(senderUserID, message)
        { Recipient_UserID = recipientUserID; }

        // Constructor for loading existing Private Messages (that are already in the DB) (NOT IMPLEMENTED YET!)
        public PrivateMessage(ulong id, ulong senderUserID, ulong recipientUserID, string username, string message, DateTime sentAt) : base(id, senderUserID, username, message, sentAt)
        {
            Recipient_UserID = recipientUserID;
            SentAt = sentAt;
        }
    }
}