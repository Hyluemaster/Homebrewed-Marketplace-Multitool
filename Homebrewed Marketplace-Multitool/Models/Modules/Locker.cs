using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Homebrewed_Marketplace_Multitool.Models.Items;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Models.Modules
{
    public class Locker : Library
    {
        public ulong UserId { get; }

        public Locker(ulong userId)
        {
            UserId = userId;
        }

        public override void LoadBooks()
        {
            var books = new List<Book>();
            using var connection = DB.CreateConnection();
            connection.Open();
            using var command = new MySqlCommand(
                "SELECT id, filename, file_content, owner FROM books " +
                "WHERE @userId = 0 OR owner = @userId",
                connection
            );
            command.Parameters.AddWithValue("@userId", UserId);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var name = reader.GetString("filename");
                var contentValue = reader["file_content"];
                var content = contentValue switch
                {
                    byte[] bytes => bytes,
                    string text => Encoding.UTF8.GetBytes(text),
                    DBNull => null,
                    _ => throw new InvalidDataException(
                        $"The file_content for book '{name}' is not stored as binary or text data.")
                };
                ulong? ownerId = reader.IsDBNull(reader.GetOrdinal("owner"))
                    ? null
                    : Convert.ToUInt64(reader["owner"]);
                books.Add(new Book(
                    Convert.ToUInt64(reader["id"]),
                    name,
                    content,
                    ownerId
                ));
            }

            Books = books;
        }

        public override List<string> AddBook(Book book)
        {
            ArgumentNullException.ThrowIfNull(book);
            book.OwnerId = UserId;

            try
            {
                InsertBook(book, UserId);
                Books.Add(book);
                return ["OK", ""];
            }
            catch (MySqlException exception)
            {
                return ["Error", $"Error occurred while adding {book.Name}: {exception.Message}"];
            }
        }

        public Book? GetBookFromLocker(ulong bookId)
        {
            using var connection = DB.CreateConnection();
            connection.Open();
            using var command = new MySqlCommand(
                "SELECT id, filename, file_content, owner FROM books " +
                "WHERE id = @bookId AND (@userId = 0 OR owner = @userId) LIMIT 1",
                connection
            );
            command.Parameters.AddWithValue("@bookId", bookId);
            command.Parameters.AddWithValue("@userId", UserId);

            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                return null;
            }

            var name = reader.GetString("filename");
            var contentValue = reader["file_content"];
            var content = contentValue switch
            {
                byte[] bytes => bytes,
                string text => Encoding.UTF8.GetBytes(text),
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

        public bool DeleteBook(ulong bookId)
        {
            using var connection = DB.CreateConnection();
            connection.Open();
            using var command = new MySqlCommand(
                "DELETE FROM books WHERE id = @bookId AND (@userId = 0 OR owner = @userId)",
                connection
            );
            command.Parameters.AddWithValue("@bookId", bookId);
            command.Parameters.AddWithValue("@userId", UserId);

            if (command.ExecuteNonQuery() != 1)
            {
                return false;
            }

            Books.RemoveAll(book => book.Id == bookId);
            return true;
        }
    }
}
