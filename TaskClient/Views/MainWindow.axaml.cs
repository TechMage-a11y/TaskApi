using Avalonia.Controls;
using Avalonia.Interactivity;
using TaskClient.ViewModels;

namespace TaskClient.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnWindowLoaded;
    }

    private void OnWindowLoaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.LoadCommand.Execute(null);
    }

    private async void OnTaskCheckBoxClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: Models.TaskItem task } checkBox && DataContext is MainViewModel vm)
        {
            await vm.ToggleCompletedAsync(task, checkBox.IsChecked == true);
        }
    }

}
