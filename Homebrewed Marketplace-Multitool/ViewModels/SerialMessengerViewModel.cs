using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Modules;
using Homebrewed_Marketplace_Multitool.Models.Services;
using MySqlConnector;

namespace Homebrewed_Marketplace_Multitool.ViewModels;

public partial class SerialMessengerViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly SerialMessenger _messenger;
    private readonly UserActions _userActions;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Task _receiveTask;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    private string _messageText = string.Empty;

    [ObservableProperty]
    private string _statusMessage = "Connecting to the message service...";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    private bool _isSending;

    public ObservableCollection<SerialMessage> Messages { get; } = new();
    public bool IsGuest => _userActions.CurrentUser is null;
    public bool CanSendMessage => !IsGuest && !IsSending;
    public string InputAvailabilityMessage => IsGuest
        ? "Sign in to send messages."
        : "Messages are visible to everyone.";

    public SerialMessengerViewModel(UserActions userActions)
    {
        ArgumentNullException.ThrowIfNull(userActions);

        _userActions = userActions;
        _userActions.CurrentUserChanged += OnCurrentUserChanged;
        _messenger = new SerialMessenger(userActions);
        StatusMessage = IsGuest
            ? "You can read messages as a guest."
            : "Connecting to the message service...";
        _receiveTask = ReceiveMessagesAsync(_lifetime.Token);
    }

    [RelayCommand(CanExecute = nameof(CanSendMessage))]
    private async Task SendMessageAsync()
    {
        var message = MessageText.Trim();
        if (message.Length == 0 || IsSending)
        {
            return;
        }

        IsSending = true;
        try
        {
            await _messenger.SendMessage(message, _lifetime.Token);
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                MessageText = string.Empty;
                StatusMessage = "Message sent.";
            });
        }
        catch (UnauthorizedAccessException exception)
        {
            Console.Error.WriteLine(exception);
            await Dispatcher.UIThread.InvokeAsync(() =>
                StatusMessage = "Sign in before sending a message.");
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            await Dispatcher.UIThread.InvokeAsync(() =>
                StatusMessage = "Could not send the message. Check the database connection.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        finally
        {
            await Dispatcher.UIThread.InvokeAsync(() => IsSending = false);
        }
    }

    public async ValueTask DisposeAsync()
    {
        _userActions.CurrentUserChanged -= OnCurrentUserChanged;
        try
        {
            await _lifetime.CancelAsync();
            await _receiveTask;
        }
        finally
        {
            _lifetime.Dispose();
        }
    }

    private void OnCurrentUserChanged(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            OnPropertyChanged(nameof(IsGuest));
            OnPropertyChanged(nameof(CanSendMessage));
            OnPropertyChanged(nameof(InputAvailabilityMessage));
            SendMessageCommand.NotifyCanExecuteChanged();
        });
    }

    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var message in _messenger.RecieveMessage(cancellationToken))
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    Messages.Add(message);
                    StatusMessage = $"{Messages.Count} message(s) loaded.";
                });
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (MySqlException exception)
        {
            Console.Error.WriteLine(exception);
            await Dispatcher.UIThread.InvokeAsync(() =>
                StatusMessage = "Could not load messages. Check the database connection.");
        }
    }
}
