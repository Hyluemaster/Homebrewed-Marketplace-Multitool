using System;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Persistence.Repositories;

public sealed class UserRepository
{
    private readonly Database _database;

    public UserRepository(Database database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public async Task<bool> Register(
        string username,
        string passwordHash,
        CancellationToken cancellationToken)
    {
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "INSERT INTO students (Username, Password) VALUES (@username, @password)",
            connection
        );
        command.Parameters.AddWithValue("@username", username);
        command.Parameters.AddWithValue("@password", passwordHash);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<UserCredentialRecord?> FindByUsername(
        string username,
        CancellationToken cancellationToken)
    {
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "SELECT UID, Username, Nickname, Password, `Group` " +
            "FROM students WHERE Username = @username LIMIT 1",
            connection
        );
        command.Parameters.AddWithValue("@username", username);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var storedUsername = reader.GetString("Username");
        var nickname = reader.IsDBNull(reader.GetOrdinal("Nickname"))
            ? storedUsername
            : reader.GetString("Nickname");
        var group = reader.IsDBNull(reader.GetOrdinal("Group"))
            ? null
            : reader.GetString("Group");

        return new UserCredentialRecord(
            Convert.ToUInt64(reader["UID"]),
            storedUsername,
            nickname,
            reader.GetString("Password"),
            group
        );
    }
}

public sealed record UserCredentialRecord(
    ulong Id,
    string Username,
    string DisplayName,
    string PasswordHash,
    string? Group);
