using System.Collections.ObjectModel;
using WifiVirtualEnv.Core;
using WifiVirtualEnv.Core.Apps;
using WifiVirtualEnv.Core.Network;
using WifiVirtualEnv.Core.SystemIntegration;

namespace WifiVirtualEnv.ViewModels;

/// <summary>
/// Main application view model
/// </summary>
public class MainViewModel : ViewModelBase
{
    private readonly AdapterManager _adapterManager;
    private readonly VirtualEnvironmentManager _environmentManager;
    private readonly AppInstaller _appInstaller;
    private readonly AppLauncher _appLauncher;
    private readonly AdapterMonitor _adapterMonitor;

    private ViewModelBase? _currentView;
    private string _statusMessage = "Ready";
    private bool _isAdminMode;

    public ViewModelBase? CurrentView
    {
        get => _currentView;
        set => SetProperty(ref _currentView, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public bool IsAdminMode
    {
        get => _isAdminMode;
        set => SetProperty(ref _isAdminMode, value);
    }

    public AdapterSelectionViewModel AdapterSelectionViewModel { get; }
    public DashboardViewModel DashboardViewModel { get; }
    public AppInstallerViewModel AppInstallerViewModel { get; }
    public AppLauncherViewModel AppLauncherViewModel { get; }

    public MainViewModel()
    {
        _adapterManager = new AdapterManager();
        _environmentManager = new VirtualEnvironmentManager();
        _appInstaller = new AppInstaller();
        _appLauncher = new AppLauncher(_environmentManager, _appInstaller);
        _adapterMonitor = new AdapterMonitor(_adapterManager);

        // Create view models
        AdapterSelectionViewModel = new AdapterSelectionViewModel(_adapterManager, this);
        DashboardViewModel = new DashboardViewModel(_environmentManager, this);
        AppInstallerViewModel = new AppInstallerViewModel(_appInstaller, this);
        AppLauncherViewModel = new AppLauncherViewModel(_appLauncher, _appInstaller, this);

        // Set initial view
        CurrentView = AdapterSelectionViewModel;

        // Check admin mode
        IsAdminMode = AdminPrivilegeChecker.IsRunningAsAdministrator();

        // Subscribe to environment events
        _environmentManager.StateChanged += OnEnvironmentStateChanged;
        _environmentManager.ErrorOccurred += OnEnvironmentError;

        // Subscribe to adapter monitor events
        _adapterMonitor.AdapterDisconnected += OnAdapterDisconnected;
        _adapterMonitor.AdapterReconnected += OnAdapterReconnected;
    }

    public void NavigateToAdapterSelection()
    {
        CurrentView = AdapterSelectionViewModel;
        StatusMessage = "Select USB Wi-Fi adapter";
    }

    public void NavigateToDashboard()
    {
        CurrentView = DashboardViewModel;
        StatusMessage = "Environment active";
    }

    public void NavigateToInstaller()
    {
        CurrentView = AppInstallerViewModel;
        StatusMessage = "Install applications";
    }

    public void NavigateToLauncher()
    {
        CurrentView = AppLauncherViewModel;
        StatusMessage = "Launch applications";
    }

    public void StartAdapterMonitoring(uint interfaceIndex)
    {
        _adapterMonitor.StartMonitoring(interfaceIndex);
    }

    private void OnEnvironmentStateChanged(object? sender, EnvironmentState state)
    {
        StatusMessage = state switch
        {
            EnvironmentState.Running => "Environment running",
            EnvironmentState.Paused => "Environment paused (adapter disconnected)",
            EnvironmentState.Stopped => "Environment stopped",
            _ => "Unknown state"
        };
    }

    private void OnEnvironmentError(object? sender, string error)
    {
        StatusMessage = $"Error: {error}";
    }

    private void OnAdapterDisconnected(object? sender, EventArgs e)
    {
        _environmentManager.Pause();
        StatusMessage = "USB adapter disconnected - environment paused";
    }

    private void OnAdapterReconnected(object? sender, EventArgs e)
    {
        _environmentManager.Resume();
        StatusMessage = "USB adapter reconnected - environment resumed";
    }
}
