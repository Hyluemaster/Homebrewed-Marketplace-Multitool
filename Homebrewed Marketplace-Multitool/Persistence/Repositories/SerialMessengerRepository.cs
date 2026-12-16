using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Homebrewed_Marketplace_Multitool.Models.Items;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Persistence.Repositories;

public sealed class SerialMessengerRepository
{
    private readonly Database _database;

    public SerialMessengerRepository(Database database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public async Task<List<SerialMessage>> LoadMessagesAfter(
        ulong lastMessageId,
        CancellationToken cancellationToken)
    {
        var messages = new List<SerialMessage>();
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "SELECT m.MID, m.UID, COALESCE(u.Nickname, u.Username) AS DisplayName, " +
            "u.Username AS Username, m.Message, m.SentAt " +
            "FROM messages m " +
            "INNER JOIN students u ON m.UID = u.UID " +
            "WHERE m.MID > @lastMessageId " +
            "ORDER BY m.MID ASC",
            connection
        );
        command.Parameters.AddWithValue("@lastMessageId", lastMessageId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            messages.Add(new SerialMessage(
                Convert.ToUInt64(reader["MID"]),
                Convert.ToUInt64(reader["UID"]),
                reader.GetString("DisplayName"),
                reader.GetString("Username"),
                reader.GetString("Message"),
                reader.GetDateTime("SentAt")
            ));
        }

        return messages;
    }

    public async Task AddMessage(
        SerialMessage message,
        CancellationToken cancellationToken)
    {
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "INSERT INTO messages (UID, Message) VALUES (@userId, @message)",
            connection
        );
        command.Parameters.AddWithValue("@userId", message.Sender_UserID);
        command.Parameters.AddWithValue("@message", message.Message);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
