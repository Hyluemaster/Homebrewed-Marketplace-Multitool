using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Homebrewed_Marketplace_Multitool.Models.Items;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Persistence.Repositories;

public sealed class ShowcaseProgramRepository
{
    private readonly Database _database;

    public ShowcaseProgramRepository(Database database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public async Task<List<ShowcaseProgram>> ListPrograms(CancellationToken cancellationToken)
    {
        var programs = new List<ShowcaseProgram>();
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "SELECT p.PID, p.Name, p.Creator, " +
            "COALESCE(NULLIF(CAST(u.Nickname AS CHAR), ''), " +
            "NULLIF(CAST(u.Username AS CHAR), ''), CONCAT('User ', p.Creator)) AS CreatorName, " +
            "p.Description " +
            "FROM playground p " +
            "LEFT JOIN students u ON u.UID = p.Creator " +
            "ORDER BY p.Name ASC, CreatorName ASC, p.PID ASC",
            connection
        );

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            programs.Add(ReadProgram(reader));
        }

        return programs;
    }

    public async Task<ShowcaseProgram?> GetProgram(
        ulong programId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "SELECT p.PID, p.Name, p.Creator, " +
            "COALESCE(NULLIF(CAST(u.Nickname AS CHAR), ''), " +
            "NULLIF(CAST(u.Username AS CHAR), ''), CONCAT('User ', p.Creator)) AS CreatorName, " +
            "p.Description " +
            "FROM playground p " +
            "LEFT JOIN students u ON u.UID = p.Creator " +
            "WHERE p.PID = @programId LIMIT 1",
            connection
        );
        command.Parameters.AddWithValue("@programId", programId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadProgram(reader) : null;
    }

    public async Task<byte[]?> GetProgramContent(
        ulong programId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "SELECT `ZIP-Content` FROM playground WHERE PID = @programId LIMIT 1",
            connection
        );
        command.Parameters.AddWithValue("@programId", programId);

        var content = await command.ExecuteScalarAsync(cancellationToken);
        return content switch
        {
            byte[] bytes => bytes,
            null or DBNull => null,
            _ => throw new InvalidOperationException(
                $"The ZIP-Content for showcase program {programId} is not stored as binary data.")
        };
    }

    public async Task<ShowcaseProgram> AddProgram(
        string name,
        ulong creatorId,
        string description,
        byte[] zipContent,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(zipContent);

        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "INSERT INTO playground (Name, Creator, Description, `ZIP-Content`) " +
            "VALUES (@name, @creator, @description, @zipContent)",
            connection
        );
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@creator", creatorId);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.Add("@zipContent", MySqlDbType.LongBlob).Value = zipContent;
        await command.ExecuteNonQueryAsync(cancellationToken);

        return new ShowcaseProgram(
            Convert.ToUInt64(command.LastInsertedId),
            name,
            creatorId,
            $"User {creatorId}",
            description
        );
    }

    public async Task<bool> DeleteProgram(
        ulong programId,
        ulong requesterId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _database.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            "DELETE FROM playground " +
            "WHERE PID = @programId AND (@requesterId = 0 OR Creator = @requesterId)",
            connection
        );
        command.Parameters.AddWithValue("@programId", programId);
        command.Parameters.AddWithValue("@requesterId", requesterId);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static ShowcaseProgram ReadProgram(MySqlDataReader reader)
    {
        var creatorName = reader.GetString("CreatorName");
        return new ShowcaseProgram(
            Convert.ToUInt64(reader["PID"]),
            reader.GetString("Name"),
            Convert.ToUInt64(reader["Creator"]),
            creatorName,
            reader.GetString("Description")
        );
    }
}
