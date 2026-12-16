using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Homebrewed_Marketplace_Multitool.Models.Items;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Persistence.Repositories;

public sealed class PhoneRepository
{
    private readonly Database _database;

    public PhoneRepository(Database database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public async Task<List<User>> GetContacts(
        ulong userId,
        CancellationToken cancellationToken)
    {
        var contacts = new List<User>();
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "SELECT u.UID, u.Username, u.Nickname, u.`Group` " +
            "FROM (" +
            "  SELECT CASE WHEN SUID = @userId THEN RUID ELSE SUID END AS ContactId, " +
            "         MAX(SentAt) AS LastMessageAt " +
            "  FROM private_messages " +
            "  WHERE SUID = @userId OR RUID = @userId " +
            "  GROUP BY ContactId" +
            ") recent " +
            "INNER JOIN students u ON u.UID = recent.ContactId " +
            "ORDER BY recent.LastMessageAt DESC, u.UID ASC",
            connection
        );
        command.Parameters.AddWithValue("@userId", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            contacts.Add(ReadUser(reader));
        }

        return contacts;
    }

    public async Task<List<PrivateMessage>> LoadMessages(
        ulong userId,
        ulong contactId,
        CancellationToken cancellationToken)
    {
        var messages = new List<PrivateMessage>();
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "SELECT pm.PMID, pm.SUID, pm.RUID, pm.Message, pm.SentAt, " +
            "COALESCE(sender.Nickname, sender.Username) AS SenderName " +
            "FROM private_messages pm " +
            "LEFT JOIN students sender ON sender.UID = pm.SUID " +
            "WHERE (pm.SUID = @userId AND pm.RUID = @contactId) " +
            "   OR (pm.SUID = @contactId AND pm.RUID = @userId) " +
            "ORDER BY pm.SentAt ASC, pm.PMID ASC",
            connection
        );
        command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@contactId", contactId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var senderName = ReadOptionalText(reader, "SenderName")
                ?? $"User {reader["SUID"]}";
            messages.Add(new PrivateMessage(
                Convert.ToUInt64(reader["PMID"]),
                Convert.ToUInt64(reader["SUID"]),
                Convert.ToUInt64(reader["RUID"]),
                senderName,
                reader.GetString("Message"),
                reader.GetDateTime("SentAt")
            ));
        }

        return messages;
    }

    public async Task<PrivateMessage> SendMessage(
        ulong senderUserId,
        ulong recipientUserId,
        string message,
        CancellationToken cancellationToken)
    {
        var outgoingMessage = new PrivateMessage(senderUserId, recipientUserId, message);
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using (var command = new MySqlCommand(
            "INSERT INTO private_messages (SUID, RUID, Message) " +
            "VALUES (@senderUserId, @recipientUserId, @message)",
            connection
        ))
        {
            command.Parameters.AddWithValue("@senderUserId", outgoingMessage.Sender_UserID);
            command.Parameters.AddWithValue("@recipientUserId", outgoingMessage.Recipient_UserID);
            command.Parameters.Add("@message", MySqlDbType.Text).Value = outgoingMessage.Message;
            await command.ExecuteNonQueryAsync(cancellationToken);
            outgoingMessage.Id = Convert.ToUInt64(command.LastInsertedId);
        }

        await using (var command = new MySqlCommand(
            "SELECT SentAt FROM private_messages WHERE PMID = @messageId",
            connection
        ))
        {
            command.Parameters.AddWithValue("@messageId", outgoingMessage.Id);
            var sentAt = await command.ExecuteScalarAsync(cancellationToken);
            if (sentAt is null || sentAt is DBNull)
            {
                throw new InvalidOperationException("The saved private message has no SentAt value.");
            }

            outgoingMessage.SentAt = Convert.ToDateTime(sentAt);
        }

        return outgoingMessage;
    }

    public async Task<List<User>> SearchUsers(
        ulong userId,
        string username,
        CancellationToken cancellationToken)
    {
        var users = new List<User>();
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "SELECT u.UID, u.Username, u.Nickname, u.`Group`, " +
            "MAX(pm.SentAt) AS LastMessageAt " +
            "FROM students u " +
            "LEFT JOIN private_messages pm " +
            "  ON (pm.SUID = @userId AND pm.RUID = u.UID) " +
            "  OR (pm.RUID = @userId AND pm.SUID = u.UID) " +
            "WHERE u.UID <> @userId AND u.Username LIKE @username " +
            "GROUP BY u.UID, u.Username, u.Nickname, u.`Group` " +
            "ORDER BY CASE WHEN MAX(pm.PMID) IS NULL THEN 1 ELSE 0 END ASC, " +
            "         MAX(pm.SentAt) DESC, LOWER(u.Username) ASC",
            connection
        );
        command.Parameters.AddWithValue("@userId", userId);
        command.Parameters.AddWithValue("@username", $"%{username}%");

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            users.Add(ReadUser(reader));
        }

        return users;
    }

    private static User ReadUser(MySqlDataReader reader)
    {
        var username = ReadRequiredText(reader, "Username");
        var displayName = ReadOptionalText(reader, "Nickname") ?? username;
        var group = ReadOptionalText(reader, "Group");

        return new User(
            Convert.ToUInt64(reader["UID"]),
            displayName,
            username,
            group
        );
    }

    private static string ReadRequiredText(MySqlDataReader reader, string columnName)
    {
        var value = ReadOptionalText(reader, columnName);
        return value ?? throw new InvalidDataException(
            $"The {columnName} column cannot be NULL when loading a user.");
    }

    private static string? ReadOptionalText(MySqlDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal)
            ? null
            : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    }
}
