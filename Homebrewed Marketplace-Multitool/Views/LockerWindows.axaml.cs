using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Services;
using Homebrewed_Marketplace_Multitool.ViewModels;

namespace Homebrewed_Marketplace_Multitool.Views;

public partial class LockerWindows : Window
{
    private readonly LockerViewModel _viewModel;

    public LockerWindows() : this(new UserActions())
    {
    }

    public LockerWindows(UserActions userActions)
    {
        InitializeComponent();
        _viewModel = new LockerViewModel(userActions);
        DataContext = _viewModel;
        Closed += OnClosed;
    }

    private async void OnAddBookClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Add a file to your locker",
                AllowMultiple = false
            });
            var file = files.FirstOrDefault();
            if (file is null)
            {
                return;
            }

            await using var input = await file.OpenReadAsync();
            using var contents = new MemoryStream();
            await input.CopyToAsync(contents);
            await _viewModel.AddBookAsync(
                new Book(0, file.Name, contents.ToArray(), ownerId: null)
            );
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException exception)
        {
            Console.Error.WriteLine(exception);
            _viewModel.ReportImportError($"Could not read the selected file: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            Console.Error.WriteLine(exception);
            _viewModel.ReportImportError("Access to the selected file was denied.");
        }
    }

    private async void OnDownloadBookClick(object? sender, RoutedEventArgs e)
    {
        var selectedBook = _viewModel.SelectedBook;
        if (selectedBook is null)
        {
            return;
        }

        try
        {
            await _viewModel.GetBookFromLockerCommand.ExecuteAsync(selectedBook.Id);
            var book = _viewModel.RetrievedBook;
            if (book?.Content is null)
            {
                _viewModel.ReportImportError("This book has no file content to download.");
                return;
            }

            var destination = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Download book",
                SuggestedFileName = Path.GetFileName(book.Name)
            });
            if (destination is null)
            {
                return;
            }

            await using var output = await destination.OpenWriteAsync();
            await output.WriteAsync(book.Content);
            _viewModel.ReportImportError($"Downloaded {book.Name}.");
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException exception)
        {
            Console.Error.WriteLine(exception);
            _viewModel.ReportImportError($"Could not save the selected file: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            Console.Error.WriteLine(exception);
            _viewModel.ReportImportError("Access to the download location was denied.");
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.Dispose();
    }
}
