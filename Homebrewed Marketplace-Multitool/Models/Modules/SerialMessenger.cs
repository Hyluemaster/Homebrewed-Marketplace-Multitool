using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Services;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Models.Modules
{
    public class SerialMessenger
    {
        private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(2);
        private readonly UserActions _userActions;
        private bool isGuest;

        public Database DB { get; }

        public SerialMessenger(UserActions userActions)
        {
            ArgumentNullException.ThrowIfNull(userActions);

            _userActions = userActions;
            DB = userActions.DB;
            isGuest = userActions.CurrentUser is null;
        }

        public async IAsyncEnumerable<SerialMessage> RecieveMessage(
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            ulong lastMessageId = 0;

            while (true)
            {
                var newMessages = new List<SerialMessage>();
                await using (var connection = await DB.OpenConnectionAsync(cancellationToken))
                await using (var command = new MySqlCommand(
                    "SELECT m.MID, m.UID, COALESCE(u.Nickname, u.Username) AS DisplayName, " +
                    "u.Username AS Username, m.Message, m.SentAt " +
                    "FROM messages m " +
                    "INNER JOIN students u ON m.UID = u.UID " +
                    "WHERE m.MID > @lastMessageId " +
                    "ORDER BY m.MID ASC",
                    connection
                ))
                {
                    command.Parameters.AddWithValue("@lastMessageId", lastMessageId);
                    await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        newMessages.Add(new SerialMessage(
                            Convert.ToUInt64(reader["MID"]),
                            Convert.ToUInt64(reader["UID"]),
                            reader.GetString("DisplayName"),
                            reader.GetString("Username"),
                            reader.GetString("Message"),
                            reader.GetDateTime("SentAt")
                        ));
                    }
                }

                foreach (var message in newMessages)
                {
                    lastMessageId = message.Id;
                    yield return message;
                }

                await Task.Delay(PollingInterval, cancellationToken);
            }
        }

        public async Task SendMessage(
            string message,
            CancellationToken cancellationToken = default)
        {
            var currentUser = _userActions.CurrentUser;
            if (currentUser is null)
            {
                isGuest = true;
                throw new UnauthorizedAccessException("A user must be logged in to send messages.");
            }
            isGuest = false;

            var outgoingMessage = new SerialMessage(currentUser.Id, message);
            await using var connection = await DB.OpenConnectionAsync(cancellationToken);
            await using var command = new MySqlCommand(
                "INSERT INTO messages (UID, Message) VALUES (@userId, @message)",
                connection
            );
            command.Parameters.AddWithValue("@userId", outgoingMessage.Sender_UserID);
            command.Parameters.AddWithValue("@message", outgoingMessage.Message);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}
