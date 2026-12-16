using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Homebrewed_Marketplace_Multitool.Models.Items;
using Homebrewed_Marketplace_Multitool.Models.Services;
using Homebrewed_Marketplace_Multitool.ViewModels;

namespace Homebrewed_Marketplace_Multitool.Views;

public partial class BlackboardWindow : Window
{
    private readonly BlackboardViewModel _viewModel;

    public BlackboardWindow() : this(new UserActions())
    {
    }

    public BlackboardWindow(UserActions userActions)
    {
        ArgumentNullException.ThrowIfNull(userActions);
        InitializeComponent();
        _viewModel = new BlackboardViewModel(userActions);
        DataContext = _viewModel;
        Closed += OnClosed;
    }

    private async void OnPostSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox { SelectedItem: BlackboardPost post })
        {
            await _viewModel.LoadPostCommand.ExecuteAsync(post);
        }
        else
        {
            await _viewModel.LoadPostCommand.ExecuteAsync(null);
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.Dispose();
    }
}