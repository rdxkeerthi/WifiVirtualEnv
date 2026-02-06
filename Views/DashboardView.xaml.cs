using System.Windows;
using System.Windows.Controls;
using WifiVirtualEnv.ViewModels;

namespace WifiVirtualEnv.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
    }

    private void InstallApps_Click(object sender, RoutedEventArgs e)
    {
        var mainWindow = Window.GetWindow(this);
        if (mainWindow?.DataContext is MainViewModel mainViewModel)
        {
            mainViewModel.NavigateToInstaller();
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
