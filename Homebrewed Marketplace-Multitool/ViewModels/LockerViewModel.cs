using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Modules;
using Homebrewed_Marketplace_Multitool.Models.Services;
using MySqlConnector;
using System.Xml;

namespace Homebrewed_Marketplace_Multitool.ViewModels;

public partial class LockerViewModel : ViewModelBase, IDisposable
{
    private readonly UserActions _userActions;
    private Locker? _locker;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAccessLocker))]
    [NotifyPropertyChangedFor(nameof(CanDeleteBook))]
    [NotifyCanExecuteChangedFor(nameof(AddBookCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteBookCommand))]
    [NotifyCanExecuteChangedFor(nameof(GetBookFromLockerCommand))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = "Sign in to open your locker.";

    [ObservableProperty]
    private Book? _selectedBook;

    [ObservableProperty]
    private Book? _retrievedBook;

    [ObservableProperty]
    private string _previewText = "Select a book from the shelf to preview it.";

    public ObservableCollection<Book> Books { get; } = new();
    public bool IsLoggedIn => _userActions.CurrentUser is not null;

    public bool CanAccessLocker => !IsBusy && _locker is not null;
    public bool CanDeleteBook => CanAccessLocker && SelectedBook is not null;
    public bool HasSelectedBook => SelectedBook is not null;

    public string GetColourCode(Book book) => _locker?.GetColourCode(book) ?? "#708090";

    public void ReportImportError(string message)
    {
        StatusMessage = message;
    }

    public LockerViewModel(UserActions userActions)
    {
        ArgumentNullException.ThrowIfNull(userActions);
        _userActions = userActions;
        UpdateLocker();
        _userActions.CurrentUserChanged += OnCurrentUserChanged;
    }

    public void Dispose()
    {
        _userActions.CurrentUserChanged -= OnCurrentUserChanged;
    }

    [RelayCommand(CanExecute = nameof(CanAccessLocker))]
    private async Task RefreshAsync()
    {
        var locker = _locker;
        if (locker is null)
        {
            StatusMessage = "Sign in to open your locker.";
            return;
        }

        IsBusy = true;
        try
        {
            await Task.Run(locker.LoadBooks);
            Books.Clear();
            foreach (var book in locker.GetAllBooks())
            {
                Books.Add(book);
            }

            SelectedBook = null;
            RetrievedBook = null;
            PreviewText = "Select a book from the shelf to preview it.";
            StatusMessage = Books.Count == 0
                ? "Your locker is empty."
                : $"{Books.Count} book(s) loaded.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not load your locker. Check the database connection.";
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "The books table contains an unsupported file_content value.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAccessLocker))]
    public async Task AddBookAsync(Book book)
    {
        ArgumentNullException.ThrowIfNull(book);
        var locker = _locker;
        if (locker is null)
        {
            StatusMessage = "Sign in before adding a book to your locker.";
            return;
        }

        if (IsBusy)
        {
            StatusMessage = "Please wait for the current locker operation to finish.";
            return;
        }

        IsBusy = true;
        StatusMessage = $"Adding {book.Name}...";
        try
        {
            var result = await Task.Run(() => locker.AddBook(book));
            if (result[0] != "OK")
            {
                Console.Error.WriteLine(result[1]);
                StatusMessage = result[1];
                return;
            }

            Books.Add(book);
            SelectedBook = book;
            StatusMessage = $"Added {book.Name} to your locker.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = $"Could not add {book.Name}. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDeleteBook))]
    private async Task DeleteBookAsync(Book book)
    {
        if (book is null)
        {
            return;
        }
        var locker = _locker;
        if (locker is null)
        {
            StatusMessage = "Sign in before deleting a book from your locker.";
            return;
        }

        IsBusy = true;
        try
        {
            var deleted = await Task.Run(() => locker.DeleteBook(book.Id));
            if (!deleted)
            {
                StatusMessage = "The book was not found in your locker.";
                return;
            }

            Books.Remove(book);
            if (SelectedBook?.Id == book.Id)
            {
                SelectedBook = null;
                PreviewText = "Select a book from the shelf to preview it.";
            }

            if (RetrievedBook?.Id == book.Id)
            {
                RetrievedBook = null;
            }

            StatusMessage = $"Deleted {book.Name}.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not delete the book. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAccessLocker))]
    private async Task GetBookFromLockerAsync(ulong bookId)
    {
        var locker = _locker;
        if (locker is null)
        {
            StatusMessage = "Sign in to retrieve a book from your locker.";
            return;
        }

        IsBusy = true;
        try
        {
            RetrievedBook = await Task.Run(() => locker.GetBookFromLocker(bookId));
            StatusMessage = RetrievedBook is null
                ? "The book was not found in your locker."
                : $"Ready to download {RetrievedBook.Name}.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not retrieve the book. Check the database connection.";
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = $"Could not retrieve the book: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OnCurrentUserChanged(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(UpdateLocker);
    }

    private void UpdateLocker()
    {
        var currentUser = _userActions.CurrentUser;
        _locker = currentUser is null ? null : new Locker(currentUser.Id);
        Books.Clear();
        SelectedBook = null;
        RetrievedBook = null;
        PreviewText = "Select a book from the shelf to preview it.";
        OnPropertyChanged(nameof(IsLoggedIn));
        OnPropertyChanged(nameof(CanAccessLocker));
        OnPropertyChanged(nameof(CanDeleteBook));
        OnPropertyChanged(nameof(HasSelectedBook));
        RefreshCommand.NotifyCanExecuteChanged();
        AddBookCommand.NotifyCanExecuteChanged();
        DeleteBookCommand.NotifyCanExecuteChanged();
        GetBookFromLockerCommand.NotifyCanExecuteChanged();

        if (_locker is null)
        {
            StatusMessage = "Sign in to open your locker.";
            return;
        }

        StatusMessage = "Loading your locker...";
        _ = RefreshCommand.ExecuteAsync(null);
    }

    partial void OnSelectedBookChanged(Book? value)
    {
        OnPropertyChanged(nameof(CanDeleteBook));
        OnPropertyChanged(nameof(HasSelectedBook));
        DeleteBookCommand.NotifyCanExecuteChanged();
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (SelectedBook is null)
        {
            PreviewText = "Select a book from the shelf to preview it.";
            return;
        }

        try
        {
            PreviewText = BookDocumentReader.Read(SelectedBook);
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception);
            PreviewText = $"Could not read this file: {exception.Message}";
        }
        catch (XmlException exception)
        {
            Console.Error.WriteLine(exception);
            PreviewText = $"Could not read this document: {exception.Message}";
        }
    }
}
