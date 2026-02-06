using System.Collections.ObjectModel;
using System.Windows.Input;
using WifiVirtualEnv.Core;
using WifiVirtualEnv.Core.Network;

namespace WifiVirtualEnv.ViewModels;

/// <summary>
/// Process information for display
/// </summary>
public class ProcessInfo
{
    public required int ProcessId { get; init; }
    public required string ProcessName { get; init; }
    public required string WindowTitle { get; init; }
}

/// <summary>
/// ViewModel for environment dashboard
/// </summary>
public class DashboardViewModel : ViewModelBase
{
    private readonly VirtualEnvironmentManager _environmentManager;
    private readonly MainViewModel _mainViewModel;
    private readonly System.Threading.Timer _refreshTimer;

    private NetworkAdapterInfo? _selectedAdapter;
    private string _environmentStatus = "Stopped";
    private bool _isRunning;

    public NetworkAdapterInfo? SelectedAdapter
    {
        get => _selectedAdapter;
        set => SetProperty(ref _selectedAdapter, value);
    }

    public string EnvironmentStatus
    {
        get => _environmentStatus;
        set => SetProperty(ref _environmentStatus, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        set => SetProperty(ref _isRunning, value);
    }

    public ObservableCollection<ProcessInfo> RunningProcesses { get; } = new();

    public ICommand StopEnvironmentCommand { get; }
    public ICommand RefreshProcessesCommand { get; }

    public DashboardViewModel(VirtualEnvironmentManager environmentManager, MainViewModel mainViewModel)
    {
        _environmentManager = environmentManager ?? throw new ArgumentNullException(nameof(environmentManager));
        _mainViewModel = mainViewModel ?? throw new ArgumentNullException(nameof(mainViewModel));

        StopEnvironmentCommand = new RelayCommand(_ => StopEnvironment(), _ => IsRunning);
        RefreshProcessesCommand = new RelayCommand(_ => RefreshProcesses());

        _refreshTimer = new System.Threading.Timer(_ => RefreshProcesses(), null, Timeout.Infinite, Timeout.Infinite);

        _environmentManager.StateChanged += OnStateChanged;
    }

    public void Initialize(NetworkAdapterInfo adapter)
    {
        SelectedAdapter = adapter;
        _environmentManager.Initialize(adapter);
        IsRunning = true;
        UpdateStatus();
        
        // Start auto-refresh every 2 seconds
        _refreshTimer.Change(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
    }

    private void StopEnvironment()
    {
        _environmentManager.Stop();
        IsRunning = false;
        UpdateStatus();
        _refreshTimer.Change(Timeout.Infinite, Timeout.Infinite);
        RunningProcesses.Clear();
    }

    private void RefreshProcesses()
    {
        try
        {
            var processes = _environmentManager.GetRunningProcesses();
            
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                RunningProcesses.Clear();
                foreach (var proc in processes)
                {
                    try
                    {
                        RunningProcesses.Add(new ProcessInfo
                        {
                            ProcessId = proc.Id,
                            ProcessName = proc.ProcessName,
                            WindowTitle = proc.MainWindowTitle
                        });
                    }
                    catch
                    {
                        // Process may have exited
                    }
                }
            });
        }
        catch
        {
            // Ignore errors
        }
    }

    private void OnStateChanged(object? sender, EnvironmentState state)
    {
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        EnvironmentStatus = _environmentManager.State switch
        {
            EnvironmentState.Running => "Running",
            EnvironmentState.Paused => "Paused (Adapter Disconnected)",
            EnvironmentState.Stopped => "Stopped",
            _ => "Unknown"
        };

        IsRunning = _environmentManager.State == EnvironmentState.Running;
        ((RelayCommand)StopEnvironmentCommand).RaiseCanExecuteChanged();
    }
}
