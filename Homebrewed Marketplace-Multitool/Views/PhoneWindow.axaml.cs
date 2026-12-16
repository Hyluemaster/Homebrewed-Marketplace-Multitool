using System;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Homebrewed_Marketplace_Multitool.Models.Services;
using Homebrewed_Marketplace_Multitool.ViewModels;

namespace Homebrewed_Marketplace_Multitool.Views;

public partial class PhoneWindow : Window
{
    private readonly PhoneViewModel? _viewModel;

    public PhoneWindow()
    {
        InitializeComponent();
        Closed += OnClosed;
    }

    public PhoneWindow(UserActions userActions) : this()
    {
        _viewModel = new PhoneViewModel(userActions);
        DataContext = _viewModel;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel?.Dispose();
    }
}
