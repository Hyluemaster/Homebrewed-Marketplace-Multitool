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

namespace Homebrewed_Marketplace_Multitool.ViewModels;

public partial class PhoneViewModel : ViewModelBase, IDisposable
{
    private readonly Phone _phone;
    private readonly UserActions _userActions;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeopleListTitle))]
    [NotifyPropertyChangedFor(nameof(CanSearchUsers))]
    [NotifyCanExecuteChangedFor(nameof(SearchUsersCommand))]
    private string _searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSendMessage))]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    private string _messageText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSearchUsers))]
    [NotifyPropertyChangedFor(nameof(CanSendMessage))]
    [NotifyPropertyChangedFor(nameof(CanComposeMessage))]
    [NotifyPropertyChangedFor(nameof(CanRefreshContacts))]
    [NotifyCanExecuteChangedFor(nameof(RefreshContactsCommand))]
    [NotifyCanExecuteChangedFor(nameof(SearchUsersCommand))]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSendMessage))]
    [NotifyPropertyChangedFor(nameof(CanComposeMessage))]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    private User? _selectedContact;

    [ObservableProperty]
    private string _statusMessage = "Sign in to view your messages.";

    public ObservableCollection<User> Contacts { get; } = new();
    public ObservableCollection<User> SearchResults { get; } = new();
    public ObservableCollection<User> DisplayedUsers { get; } = new();
    public ObservableCollection<PrivateMessage> Messages { get; } = new();

    public bool IsLoggedIn => _userActions.CurrentUser is not null;
    public bool CanRefreshContacts => IsLoggedIn && !IsBusy;
    public bool CanSearchUsers => IsLoggedIn && !IsBusy && !string.IsNullOrWhiteSpace(SearchText);
    public bool CanSendMessage =>
        IsLoggedIn
        && !IsBusy
        && SelectedContact is not null
        && !string.IsNullOrWhiteSpace(MessageText);
    public bool CanComposeMessage => IsLoggedIn && !IsBusy && SelectedContact is not null;
    public string PeopleListTitle =>
        string.IsNullOrWhiteSpace(SearchText) ? "Recent conversations" : "Search results";

    public PhoneViewModel(UserActions userActions, Phone? phone = null)
    {
        ArgumentNullException.ThrowIfNull(userActions);
        _userActions = userActions;
        _phone = phone ?? new Phone(userActions.DB);
        _userActions.CurrentUserChanged += OnCurrentUserChanged;

        if (IsLoggedIn)
        {
            _ = RefreshContactsAsync();
        }
    }

    public void Dispose()
    {
        _userActions.CurrentUserChanged -= OnCurrentUserChanged;
    }

    [RelayCommand(CanExecute = nameof(CanRefreshContacts))]
    private async Task RefreshContactsAsync()
    {
        var currentUser = _userActions.CurrentUser;
        if (currentUser is null)
        {
            ClearConversation();
            StatusMessage = "Sign in to view your messages.";
            return;
        }

        IsBusy = true;
        try
        {
            var contacts = await _phone.GetContacts(currentUser.Id);
            if (_userActions.CurrentUser?.Id != currentUser.Id)
            {
                return;
            }

            Contacts.Clear();
            foreach (var contact in contacts)
            {
                Contacts.Add(contact);
            }
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                SetDisplayedUsers(Contacts);
            }

            if (SelectedContact is not null)
            {
                SelectedContact = FindContact(SelectedContact.Id) ?? SelectedContact;
            }

            StatusMessage = Contacts.Count == 0
                ? "No conversations yet. Search for someone to start one."
                : $"{Contacts.Count} contact(s) loaded.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not load contacts. Check the database connection.";
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "A user record has an invalid username value.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanSearchUsers))]
    private async Task SearchUsersAsync()
    {
        var currentUser = _userActions.CurrentUser;
        var query = SearchText.Trim();
        if (currentUser is null || query.Length == 0)
        {
            SearchResults.Clear();
            return;
        }

        IsBusy = true;
        try
        {
            var users = await _phone.SearchUsers(currentUser.Id, query);
            if (_userActions.CurrentUser?.Id != currentUser.Id || SearchText.Trim() != query)
            {
                return;
            }

            SearchResults.Clear();
            foreach (var user in users)
            {
                SearchResults.Add(user);
            }
            SetDisplayedUsers(SearchResults);

            StatusMessage = SearchResults.Count == 0
                ? "No users found."
                : $"{SearchResults.Count} user(s) found.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not search users. Check the database connection.";
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "A user record has an invalid username value.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadConversationAsync(User contact)
    {
        var currentUser = _userActions.CurrentUser;
        if (currentUser is null)
        {
            StatusMessage = "Sign in to open a conversation.";
            return;
        }

        SelectedContact = contact;
        IsBusy = true;
        try
        {
            var messages = await _phone.LoadMessages(currentUser.Id, contact.Id);
            if (_userActions.CurrentUser?.Id != currentUser.Id || SelectedContact?.Id != contact.Id)
            {
                return;
            }

            Messages.Clear();
            foreach (var message in messages)
            {
                Messages.Add(message);
            }

            StatusMessage = messages.Count == 0
                ? $"Start a conversation with {contact.Name}."
                : $"{messages.Count} message(s) loaded.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not load this conversation. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanSendMessage))]
    private async Task SendMessageAsync()
    {
        var currentUser = _userActions.CurrentUser;
        var contact = SelectedContact;
        var text = MessageText.Trim();
        if (currentUser is null || contact is null || text.Length == 0)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var message = await _phone.SendMessage(currentUser.Id, contact.Id, text);
            if (_userActions.CurrentUser?.Id != currentUser.Id || SelectedContact?.Id != contact.Id)
            {
                return;
            }

            message.Displayname = currentUser.Name;
            message.Username = currentUser.Username.TrimStart('@');
            Messages.Add(message);
            UpsertContact(contact);
            MessageText = string.Empty;
            StatusMessage = $"Message sent to {contact.Name}.";
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            StatusMessage = "Could not send the message. Check the database connection.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private User? FindContact(ulong userId)
    {
        foreach (var contact in Contacts)
        {
            if (contact.Id == userId)
            {
                return contact;
            }
        }

        return null;
    }

    private void UpsertContact(User contact)
    {
        for (var index = Contacts.Count - 1; index >= 0; index--)
        {
            if (Contacts[index].Id == contact.Id)
            {
                Contacts.RemoveAt(index);
            }
        }

        Contacts.Insert(0, contact);
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            SetDisplayedUsers(Contacts);
        }
    }

    private void ClearConversation()
    {
        Contacts.Clear();
        SearchResults.Clear();
        DisplayedUsers.Clear();
        Messages.Clear();
        SelectedContact = null;
    }

    private void SetDisplayedUsers(ObservableCollection<User> users)
    {
        DisplayedUsers.Clear();
        foreach (var user in users)
        {
            DisplayedUsers.Add(user);
        }
    }

    private void OnCurrentUserChanged(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            OnPropertyChanged(nameof(IsLoggedIn));
            OnPropertyChanged(nameof(CanRefreshContacts));
            OnPropertyChanged(nameof(CanSearchUsers));
            OnPropertyChanged(nameof(CanSendMessage));
            OnPropertyChanged(nameof(CanComposeMessage));
            RefreshContactsCommand.NotifyCanExecuteChanged();
            SearchUsersCommand.NotifyCanExecuteChanged();
            SendMessageCommand.NotifyCanExecuteChanged();

            if (!IsLoggedIn)
            {
                ClearConversation();
                StatusMessage = "Sign in to view your messages.";
                return;
            }

            StatusMessage = "Loading your contacts...";
            _ = RefreshContactsCommand.ExecuteAsync(null);
        });
    }

    partial void OnSearchTextChanged(string value)
    {
        SearchResults.Clear();
        if (string.IsNullOrWhiteSpace(value))
            SetDisplayedUsers(Contacts);
    }

    partial void OnSelectedContactChanged(User? value)
    {
        if (value is null)
        {
            Messages.Clear();
            return;
        }

        _ = LoadConversationAsync(value);
    }
}
