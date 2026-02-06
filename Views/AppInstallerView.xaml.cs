using System.Windows;
using System.Windows.Controls;
using WifiVirtualEnv.ViewModels;

namespace WifiVirtualEnv.Views;

public partial class AppInstallerView : UserControl
{
    public AppInstallerView()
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

    private void LaunchApps_Click(object sender, RoutedEventArgs e)
    {
        var mainWindow = Window.GetWindow(this);
        if (mainWindow?.DataContext is MainViewModel mainViewModel)
        {
            mainViewModel.NavigateToLauncher();
        }
    }
}
