using Microsoft.Maui.Controls;
using StrictPeek.Services;
using StrictPeek.ViewModels;

namespace StrictPeek.Components;

public partial class ClassModeStatusView : ContentView
{
    private ClassModeViewModel _viewModel;

    public ClassModeStatusView()
    {
        InitializeComponent();
        _viewModel = new ClassModeViewModel();
        BindingContext = _viewModel;
        _viewModel.StartMonitoring();
    }

    private void OnClassModeToggled(object? sender, ToggledEventArgs e)
    {
        _viewModel.ToggleClassMode();
    }
}