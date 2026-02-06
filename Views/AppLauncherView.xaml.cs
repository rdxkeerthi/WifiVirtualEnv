using System.Windows;
using System.Windows.Controls;
using WifiVirtualEnv.ViewModels;

namespace WifiVirtualEnv.Views;

public partial class AppLauncherView : UserControl
{
    public AppLauncherView()
    {
        InitializeComponent();
    }

    private void BackToDashboard_Click(object sender, RoutedEventArgs e)
    {
        var mainWindow = Window.GetWindow(this);
        if (mainWindow?.DataContext is MainViewModel mainViewModel)
        {
            mainViewModel.NavigateToDashboard();
        }
    }

    private void InstallApps_Click(object sender, RoutedEventArgs e)
    {
        var mainWindow = Window.GetWindow(this);
        if (mainWindow?.DataContext is MainViewModel mainViewModel)
        {
            mainViewModel.NavigateToInstaller();
        }
    }
}
