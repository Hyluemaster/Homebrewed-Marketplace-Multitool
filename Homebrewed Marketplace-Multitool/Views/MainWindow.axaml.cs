using Avalonia.Controls;
using Avalonia.Interactivity;
using Homebrewed_Marketplace_Multitool.Models.Services;

namespace Homebrewed_Marketplace_Multitool.Views;

public partial class MainWindow : Window
{
    private readonly UserActions _userActions = new();

    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnLibraryClick(object? sender, RoutedEventArgs e)
    {
        new LibraryWindow().Show(this);
    }

    private void OnLockerClick(object? sender, RoutedEventArgs e)
    {
        new LockerWindows(_userActions).Show(this);
    }

    private void OnPhoneClick(object? sender, RoutedEventArgs e)
    {
        new PhoneWindow(_userActions).Show(this);
    }

    private void OnUserClick(object? sender, RoutedEventArgs e)
    {
        new UserWindow(_userActions).Show(this);
    }

    private void OnSerialMessengerClick(object? sender, RoutedEventArgs e)
    {
        new SerialMessengerWindow(_userActions).Show(this);
    }

    private void OnBlackboardClick(object? sender, RoutedEventArgs e)
    {
        new BlackboardWindow(_userActions).Show(this);
    }

    private void OnStoreClick(object? sender, RoutedEventArgs e)
    {
        new StoreWindow(_userActions).Show(this);
    }
}