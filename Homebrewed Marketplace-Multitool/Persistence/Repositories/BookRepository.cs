using System;
using System.Collections.Generic;
using System.IO;
using Homebrewed_Marketplace_Multitool.Models.Items;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Persistence.Repositories;

public sealed class BookRepository
{
    private readonly Database _database;

    public BookRepository(Database database)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public List<Book> LoadLibraryBooks()
    {
        var books = new List<Book>();
        using var connection = _database.OpenConnection();
        using var command = new MySqlCommand(
            "SELECT id, filename, file_content, owner FROM books " +
            "WHERE owner = 0 OR owner IS NULL",
            connection
        );
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            books.Add(ReadBook(reader));
        }

        return books;
    }

    public List<Book> LoadLockerBooks(ulong userId)
    {
        var books = new List<Book>();
        using var connection = _database.OpenConnection();
        using var command = new MySqlCommand(
            "SELECT id, filename, file_content, owner FROM books " +
            "WHERE @userId = 0 OR owner = @userId",
            connection
        );
        command.Parameters.AddWithValue("@userId", userId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            books.Add(ReadBook(reader));
        }

        return books;
    }

    public void AddLibraryBook(Book book)
    {
        ArgumentNullException.ThrowIfNull(book);
        book.OwnerId = null;

        try
        {
            InsertBook(book, DBNull.Value);
        }
        catch (MySqlException exception) when (exception.Number == 1048)
        {
            book.OwnerId = 0;
            InsertBook(book, 0UL);
        }
    }

    public void AddLockerBook(Book book, ulong ownerId)
    {
        ArgumentNullException.ThrowIfNull(book);
        book.OwnerId = ownerId;
        InsertBook(book, ownerId);
    }

    public void UpdateBook(Book book)
    {
        using var connection = _database.OpenConnection();
        using var command = new MySqlCommand(
            "UPDATE books SET filename = @filename, file_content = @file_content " +
            "WHERE id = @id",
            connection
        );
        command.Parameters.AddWithValue("@id", book.Id);
        command.Parameters.AddWithValue("@filename", book.Name);
        command.Parameters.Add("@file_content", MySqlDbType.LongBlob).Value =
            book.Content is null ? DBNull.Value : book.Content;
        command.ExecuteNonQuery();
    }

    public bool DeleteLibraryBook(ulong bookId)
    {
        using var connection = _database.OpenConnection();
        using var command = new MySqlCommand(
            "DELETE FROM books WHERE id = @id",
            connection
        );
        command.Parameters.AddWithValue("@id", bookId);
        return command.ExecuteNonQuery() == 1;
    }

    public Book? GetLockerBook(ulong bookId, ulong userId)
    {
        using var connection = _database.OpenConnection();
        using var command = new MySqlCommand(
            "SELECT id, filename, file_content, owner FROM books " +
            "WHERE id = @bookId AND (@userId = 0 OR owner = @userId) LIMIT 1",
            connection
        );
        command.Parameters.AddWithValue("@bookId", bookId);
        command.Parameters.AddWithValue("@userId", userId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadBook(reader) : null;
    }

    public bool DeleteLockerBook(ulong bookId, ulong userId)
    {
        using var connection = _database.OpenConnection();
        using var command = new MySqlCommand(
            "DELETE FROM books WHERE id = @bookId AND (@userId = 0 OR owner = @userId)",
            connection
        );
        command.Parameters.AddWithValue("@bookId", bookId);
        command.Parameters.AddWithValue("@userId", userId);
        return command.ExecuteNonQuery() == 1;
    }

    private void InsertBook(Book book, object ownerId)
    {
        using var connection = _database.OpenConnection();
        using var command = new MySqlCommand(
            "INSERT INTO books (filename, file_content, owner) " +
            "VALUES (@filename, @file_content, @owner)",
            connection
        );
        command.Parameters.AddWithValue("@filename", book.Name);
        command.Parameters.Add("@file_content", MySqlDbType.LongBlob).Value =
            book.Content is null ? DBNull.Value : book.Content;
        command.Parameters.AddWithValue("@owner", ownerId);
        command.ExecuteNonQuery();
        using var idCommand = new MySqlCommand("SELECT LAST_INSERT_ID()", connection);
        book.Id = Convert.ToUInt64(idCommand.ExecuteScalar());
    }

    private static Book ReadBook(MySqlDataReader reader)
    {
        var name = reader.GetString("filename");
        var contentValue = reader["file_content"];
        var content = contentValue switch
        {
            byte[] bytes => bytes,
            string text => System.Text.Encoding.UTF8.GetBytes(text),
            DBNull => null,
            _ => throw new InvalidDataException(
                $"The file_content for book '{name}' is not stored as binary or text data.")
        };
        ulong? ownerId = reader.IsDBNull(reader.GetOrdinal("owner"))
            ? null
            : Convert.ToUInt64(reader["owner"]);

        return new Book(
            Convert.ToUInt64(reader["id"]),
            name,
            content,
            ownerId
        );
    }
}
