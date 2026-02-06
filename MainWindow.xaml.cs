using System.Windows;
using WifiVirtualEnv.ViewModels;

namespace WifiVirtualEnv;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}