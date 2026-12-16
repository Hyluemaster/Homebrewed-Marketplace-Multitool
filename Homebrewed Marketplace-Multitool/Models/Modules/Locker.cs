using System;
using System.Collections.Generic;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Persistence;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Models.Modules
{
    public class Locker : Library
    {
        public ulong UserId { get; }

        public Locker(ulong userId, Database? database = null) : base(database)
        {
            UserId = userId;
        }

        public override void LoadBooks()
        {
            Books = BookRepository.LoadLockerBooks(UserId);
        }

        public override List<string> AddBook(Book book)
        {
            ArgumentNullException.ThrowIfNull(book);
            book.OwnerId = UserId;

            try
            {
                BookRepository.AddLockerBook(book, UserId);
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
            return BookRepository.GetLockerBook(bookId, UserId);
        }

        public bool DeleteBook(ulong bookId)
        {
            if (!BookRepository.DeleteLockerBook(bookId, UserId))
            {
                return false;
            }

            Books.RemoveAll(book => book.Id == bookId);
            return true;
        }
    }
}
