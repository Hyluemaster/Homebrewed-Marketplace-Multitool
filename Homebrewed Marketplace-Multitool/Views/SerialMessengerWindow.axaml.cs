using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Homebrewed_Marketplace_Multitool.Models.Services;
using Homebrewed_Marketplace_Multitool.ViewModels;

namespace Homebrewed_Marketplace_Multitool.Views;

public partial class SerialMessengerWindow : Window
{
    private readonly SerialMessengerViewModel? _viewModel;

    public SerialMessengerWindow()
    {
        InitializeComponent();
        Closed += OnClosed;
    }

    public SerialMessengerWindow(UserActions userActions) : this()
    {
        _viewModel = new SerialMessengerViewModel(userActions);
        DataContext = _viewModel;
    }

    private async void OnClosed(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            await _viewModel.DisposeAsync();
        }
    }
}