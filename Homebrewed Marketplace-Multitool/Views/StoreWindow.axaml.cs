using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Services;
using Homebrewed_Marketplace_Multitool.ViewModels;

namespace Homebrewed_Marketplace_Multitool.Views;

public partial class StoreWindow : Window
{
    private readonly StoreViewModel _viewModel;

    public StoreWindow() : this(new UserActions())
    {
    }

    public StoreWindow(UserActions userActions)
    {
        InitializeComponent();
        _viewModel = new StoreViewModel(userActions);
        DataContext = _viewModel;
        Closed += OnClosed;
    }

    private async void OnChooseArchiveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choose a ZIP archive to upload",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("ZIP archive")
                    {
                        Patterns = ["*.zip"],
                        MimeTypes = ["application/zip"]
                    }
                ]
            });
            var file = files.FirstOrDefault();
            if (file is null)
            {
                return;
            }

            await using var input = await file.OpenReadAsync();
            using var content = new MemoryStream();
            await input.CopyToAsync(content);
            _viewModel.SetUploadArchive(file.Name, content.ToArray());
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException exception)
        {
            Console.Error.WriteLine(exception);
            _viewModel.ReportUploadError($"Could not read the selected archive: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            Console.Error.WriteLine(exception);
            _viewModel.ReportUploadError("Access to the selected archive was denied.");
        }
    }

    private async void OnDownloadClick(object? sender, RoutedEventArgs e)
    {
        var program = _viewModel.LoadedProgram;
        if (program is null)
        {
            return;
        }

        try
        {
            await _viewModel.DownloadProgramCommand.ExecuteAsync(null);
            var content = _viewModel.DownloadContent;
            if (content is null)
            {
                return;
            }

            var destination = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Download showcase program",
                SuggestedFileName = GetSuggestedFileName(program),
                FileTypeChoices =
                [
                    new FilePickerFileType("ZIP archive")
                    {
                        Patterns = ["*.zip"],
                        MimeTypes = ["application/zip"]
                    }
                ]
            });
            if (destination is null)
            {
                return;
            }

            await using var output = await destination.OpenWriteAsync();
            await output.WriteAsync(content);
            _viewModel.ReportDownloadResult($"Downloaded {program.Name}.");
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException exception)
        {
            Console.Error.WriteLine(exception);
            _viewModel.ReportDownloadResult($"Could not save the archive: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            Console.Error.WriteLine(exception);
            _viewModel.ReportDownloadResult("Access to the download location was denied.");
        }
        finally
        {
            _viewModel.ClearDownloadContent();
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.Dispose();
    }

    private static string GetSuggestedFileName(ShowcaseProgram program)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars();
        var name = new string(program.Name
            .Select(character => invalidCharacters.Contains(character) ? '_' : character)
            .ToArray())
            .Trim();

        return $"{(name.Length == 0 ? $"showcase-program-{program.Id}" : name)}.zip";
    }
}
