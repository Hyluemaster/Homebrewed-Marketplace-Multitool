using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Persistence;
using Homebrewed_Marketplace_Multitool.Persistence.Repositories;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.Models.Modules
{
    public class Library
    {
        public Database DB { get; }
        protected BookRepository BookRepository { get; }
        public List<Book> Books { get; protected set; } = new List<Book>();

        public Library(Database? database = null)
        {
            DB = database ?? new Database();
            BookRepository = new BookRepository(DB);
        }

        public virtual void LoadBooks()
        {
            Books = BookRepository.LoadLibraryBooks();
        }

        public virtual List<string> AddBook(Book book)
        {
            try
            {
                BookRepository.AddLibraryBook(book);
            }
            catch (MySqlException exception)
            {
                return ["Error", $"Error occurred while adding {book.Name}: {exception.Message}"];
            }

            Books.Add(book);
            return ["OK", ""];
        }

        public virtual List<string> UpdateBook(Book book)
        {
            // Updates an existing book in the library and the database.
            var existingBook = Books.Find(b => b.Id == book.Id);
            if (existingBook != null)
            {
                try
                {
                    BookRepository.UpdateBook(book);
                    existingBook.Name = book.Name;
                    existingBook.Content = book.Content;
                    return ["OK", ""];
                }
                catch (MySqlException ex)
                {
                    return ["Error", $"Error occurred while updating {book.Name}: {ex.Message}"];
                }
            }
            else
            {
                return ["Error", "Book not found."];
            }
        }

        public virtual List<string> RemoveBook(ulong id)
        {
            // Removes a book from the library and the database.
            var book = Books.Find(b => b.Id == id);
            if (book != null)
            {
                try
                {
                    if (!BookRepository.DeleteLibraryBook(id))
                    {
                        return ["Error", "Book not found."];
                    }

                    Books.Remove(book);
                    return ["OK", ""];
                }
                catch (MySqlException ex)
                {
                    return ["Error", $"Error occurred while removing {book.Name}: {ex.Message}"];
                }
            }
            return ["Error", "Book not found."];
        }

        public virtual Book? GetBook(ulong id)
        {
            // Retrieves a book from the library by its ID.
            return Books.Find(b => b.Id == id);
        }

        public virtual List<Book> GetAllBooks()
        {
            // Retrieves all books from the library.
            return Books;
        }

        public virtual List<Book> SearchBooks(string query)
        {
            // Searches for books in the library by name.
            return Books.FindAll(b => b.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        public string GetColourCode(Book book)
        {
            var extension = Path.GetExtension(book.Name).TrimStart('.').ToLowerInvariant();
            if (extension.Length > 0)
            {
                return extension switch
                {
                    "txt" => "#FFFFFF", // White for TXT
                    "pdf" => "#FE0000", // Red for PDF
                    "doc" => "#2775e1", // Blue for DOC
                    "docx" => "#29538F", // Dark Blue for DOCX
                    "ppt" => "#f44720", // Orange for PPT
                    "pptx" => "#C9634B", // Light Brown for PPTX
                    "xls" => "#14d169", // Light Green for XLS
                    "xlsx" => "#1F7246", // Dark Green for XLSX
                    "accdb" => "#A13638", // Dark Red for ACCDB
                    "zip" => "#F0E68C", // Yellow for ZIP
                    _ => "#b017c8", // Purple for any other Extension.
                    // (Mostly to catch Files like .py, .cs, .php, .html, etc.)
                };
            }
            return "#808080"; // Default color for files with no extensions.
        }

    }
}
