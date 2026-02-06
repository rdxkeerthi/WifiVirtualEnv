using System.Collections.ObjectModel;
using System.Windows.Input;
using WifiVirtualEnv.Core.Apps;

namespace WifiVirtualEnv.ViewModels;

/// <summary>
/// ViewModel for application launcher
/// </summary>
public class AppLauncherViewModel : ViewModelBase
{
    private readonly AppLauncher _appLauncher;
    private readonly AppInstaller _appInstaller;
    private readonly MainViewModel _mainViewModel;

    private InstalledApp? _selectedApp;

    public InstalledApp? SelectedApp
    {
        get => _selectedApp;
        set
        {
            if (SetProperty(ref _selectedApp, value))
            {
                ((RelayCommand)LaunchAppCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public ObservableCollection<InstalledApp> InstalledApps { get; } = new();

    public ICommand LaunchAppCommand { get; }
    public ICommand RefreshAppsCommand { get; }

    public AppLauncherViewModel(AppLauncher appLauncher, AppInstaller appInstaller, MainViewModel mainViewModel)
    {
        _appLauncher = appLauncher ?? throw new ArgumentNullException(nameof(appLauncher));
        _appInstaller = appInstaller ?? throw new ArgumentNullException(nameof(appInstaller));
        _mainViewModel = mainViewModel ?? throw new ArgumentNullException(nameof(mainViewModel));

        LaunchAppCommand = new RelayCommand(_ => LaunchApp(), _ => CanLaunchApp());
        RefreshAppsCommand = new RelayCommand(_ => RefreshApps());

        RefreshApps();
    }

    private bool CanLaunchApp()
    {
        return SelectedApp != null;
    }

    private void LaunchApp()
    {
        if (SelectedApp == null)
        {
            return;
        }

        try
        {
            var process = _appLauncher.LaunchApp(SelectedApp);
            _mainViewModel.StatusMessage = $"Launched {SelectedApp.Name} (PID: {process.Id})";
        }
        catch (Exception ex)
        {
            _mainViewModel.StatusMessage = $"Failed to launch {SelectedApp.Name}: {ex.Message}";
        }
    }

    private void RefreshApps()
    {
        InstalledApps.Clear();
        foreach (var app in _appInstaller.InstalledApps)
        {
            InstalledApps.Add(app);
        }
    }
}
