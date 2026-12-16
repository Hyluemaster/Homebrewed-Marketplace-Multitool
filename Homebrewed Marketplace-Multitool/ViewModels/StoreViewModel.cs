using System;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Modules;
using Homebrewed_Marketplace_Multitool.Models.Services;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.ViewModels;

public partial class StoreViewModel : ViewModelBase, IDisposable
{
    private readonly Store _store;
    private readonly UserActions _userActions;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRefreshPrograms))]
    [NotifyPropertyChangedFor(nameof(CanDownloadProgram))]
    [NotifyPropertyChangedFor(nameof(CanUploadProgram))]
    [NotifyPropertyChangedFor(nameof(CanDeleteSelectedProgram))]
    [NotifyCanExecuteChangedFor(nameof(RefreshProgramsCommand))]
    [NotifyCanExecuteChangedFor(nameof(DownloadProgramCommand))]
    [NotifyCanExecuteChangedFor(nameof(UploadProgramCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteProgramCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = "Loading the Store...";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDownloadProgram))]
    [NotifyPropertyChangedFor(nameof(CanDeleteSelectedProgram))]
    [NotifyCanExecuteChangedFor(nameof(DownloadProgramCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteProgramCommand))]
    private ShowcaseProgram? _loadedProgram;

    [ObservableProperty]
    private ShowcaseProgram? _selectedProgram;

    [ObservableProperty]
    private byte[]? _downloadContent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUploadProgram))]
    [NotifyCanExecuteChangedFor(nameof(UploadProgramCommand))]
    private string _programName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUploadProgram))]
    [NotifyCanExecuteChangedFor(nameof(UploadProgramCommand))]
    private string _programDescription = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUploadProgram))]
    [NotifyCanExecuteChangedFor(nameof(UploadProgramCommand))]
    private byte[]? _uploadArchive;

    [ObservableProperty]
    private string _selectedArchiveName = "No ZIP selected";

    public ObservableCollection<ShowcaseProgram> Programs { get; } = new();

    public bool IsLoggedIn => _userActions.CurrentUser is not null;
    public bool IsGuest => !IsLoggedIn;
    public bool CanRefreshPrograms => !IsBusy;
    public bool CanDownloadProgram => !IsBusy && LoadedProgram is not null;
    public bool CanUploadProgram =>
        IsLoggedIn
        && !IsBusy
        && !string.IsNullOrWhiteSpace(ProgramName)
        && ProgramName.Trim().Length <= 50
        && !string.IsNullOrWhiteSpace(ProgramDescription)
        && ProgramDescription.Trim().Length <= 500
        && UploadArchive is not null;
    public bool CanDeleteSelectedProgram =>
        !IsBusy
        && LoadedProgram is not null
        && (_userActions.CurrentUser?.Id == 0
            || _userActions.CurrentUser?.Id == LoadedProgram.CreatorId);

    public StoreViewModel(UserActions userActions, Store? store = null)
    {
        ArgumentNullException.ThrowIfNull(userActions);
        _userActions = userActions;
        _store = store ?? new Store(userActions.DB);
        _userActions.CurrentUserChanged += OnCurrentUserChanged;
        _ = RefreshProgramsAsync();
    }

    public void Dispose()
    {
        _userActions.CurrentUserChanged -= OnCurrentUserChanged;
        DownloadContent = null;
        UploadArchive = null;
    }

    [RelayCommand(CanExecute = nameof(CanRefreshPrograms))]
    private async Task RefreshProgramsAsync()
    {
        IsBusy = true;
        try
        {
            var programs = await _store.ListPrograms();
            SelectedProgram = null;
            Programs.Clear();
            foreach (var program in programs)
            {
                Programs.Add(program);
            }

            StatusMessage = Programs.Count == 0
                ? "The Store has no products yet."
                : $"{Programs.Count} product(s) loaded.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not load Store products. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDownloadProgram))]
    private async Task DownloadProgramAsync()
    {
        var program = LoadedProgram;
        if (program is null)
        {
            return;
        }

        IsBusy = true;
        DownloadContent = null;
        try
        {
            DownloadContent = await _store.GetProgramContent(program.Id);
            StatusMessage = DownloadContent is null
                ? "The product archive is unavailable."
                : $"Ready to download {program.Name}.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not retrieve the product archive. Check the database connection.";
        }
        catch (InvalidOperationException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = $"The product archive could not be read: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUploadProgram))]
    private async Task UploadProgramAsync()
    {
        var currentUser = _userActions.CurrentUser;
        var archive = UploadArchive;
        var name = ProgramName.Trim();
        var description = ProgramDescription.Trim();
        if (currentUser is null || archive is null || !CanUploadProgram)
        {
            StatusMessage = "Sign in and provide a name, description, and ZIP archive to upload.";
            return;
        }

        IsBusy = true;
        try
        {
            var uploadedProgram = await _store.AddProgram(
                name,
                currentUser.Id,
                description,
                archive
            );
            ProgramName = string.Empty;
            ProgramDescription = string.Empty;
            UploadArchive = null;
            SelectedArchiveName = "No ZIP selected";
            StatusMessage = $"Uploaded {uploadedProgram.Name}.";

            try
            {
                var programs = await _store.ListPrograms();
                SelectedProgram = null;
                Programs.Clear();
                foreach (var program in programs)
                {
                    Programs.Add(program);
                }
            }
            catch (MySqlException exception)
            {
                Console.Error.WriteLine(exception);
                StatusMessage = $"Uploaded {uploadedProgram.Name}, but the Store list could not be refreshed.";
            }
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not upload the program. Check the database connection and table schema.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDeleteSelectedProgram))]
    private async Task DeleteProgramAsync()
    {
        var program = LoadedProgram;
        var currentUser = _userActions.CurrentUser;
        if (program is null || currentUser is null)
        {
            StatusMessage = "Sign in as the creator or system user to delete this listing.";
            return;
        }

        IsBusy = true;
        try
        {
            var deleted = await _store.DeleteProgram(program.Id, currentUser.Id);
            if (!deleted)
            {
                StatusMessage = "The listing was not found or you do not have permission to delete it.";
                return;
            }

            var listedProgram = FindProgram(program.Id);
            SelectedProgram = null;
            if (listedProgram is not null)
            {
                Programs.Remove(listedProgram);
            }
            StatusMessage = $"Deleted {program.Name}.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not delete the listing. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public bool SetUploadArchive(string fileName, byte[] content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(content);
        UploadArchive = null;
        SelectedArchiveName = "No ZIP selected";

        if (!Path.GetExtension(fileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            StatusMessage = "Only ZIP archives can be uploaded.";
            return false;
        }

        try
        {
            using var stream = new MemoryStream(content, writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            if (archive.Entries.Count == 0)
            {
                StatusMessage = "The ZIP archive is empty.";
                return false;
            }
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "The selected file is not a valid ZIP archive.";
            return false;
        }

        UploadArchive = content;
        SelectedArchiveName = Path.GetFileName(fileName);
        StatusMessage = $"{SelectedArchiveName} is ready to upload.";
        return true;
    }

    public void ReportUploadError(string message)
    {
        StatusMessage = message;
    }

    public void ClearDownloadContent()
    {
        DownloadContent = null;
    }

    public void ReportDownloadResult(string message)
    {
        StatusMessage = message;
    }

    private async Task LoadProgramDetailsAsync(ShowcaseProgram program)
    {
        LoadedProgram = null;
        DownloadContent = null;
        IsBusy = true;
        try
        {
            var details = await _store.GetProgram(program.Id);
            if (SelectedProgram?.Id != program.Id)
            {
                return;
            }

            LoadedProgram = details;
            StatusMessage = details is null
                ? "This product could not be found."
                : $"Viewing {details.Name}.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not load product details. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private ShowcaseProgram? FindProgram(ulong id)
    {
        foreach (var program in Programs)
        {
            if (program.Id == id)
            {
                return program;
            }
        }

        return null;
    }

    private void OnCurrentUserChanged(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            OnPropertyChanged(nameof(IsLoggedIn));
            OnPropertyChanged(nameof(IsGuest));
            OnPropertyChanged(nameof(CanUploadProgram));
            OnPropertyChanged(nameof(CanDeleteSelectedProgram));
            UploadProgramCommand.NotifyCanExecuteChanged();
            DeleteProgramCommand.NotifyCanExecuteChanged();
        });
    }

    partial void OnSelectedProgramChanged(ShowcaseProgram? value)
    {
        if (value is null)
        {
            LoadedProgram = null;
            DownloadContent = null;
            return;
        }

        _ = LoadProgramDetailsAsync(value);
    }
}
