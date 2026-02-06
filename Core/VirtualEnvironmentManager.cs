using WifiVirtualEnv.Core.Network;
using WifiVirtualEnv.Core.Process;
using System.IO;

namespace WifiVirtualEnv.Core;

/// <summary>
/// Environment state
/// </summary>
public enum EnvironmentState
{
    Stopped,
    Running,
    Paused
}

/// <summary>
/// Orchestrates the virtual environment lifecycle
/// </summary>
public class VirtualEnvironmentManager : IDisposable
{
    private readonly AdapterManager _adapterManager;
    private readonly ProcessGroupController _processGroupController;
    private readonly NetworkIsolationEngine _networkIsolationEngine;
    
    private NetworkAdapterInfo? _usbWifiAdapter;
    private NetworkAdapterInfo? _builtInWifiAdapter;
    private EnvironmentState _state = EnvironmentState.Stopped;
    private bool _disposed;

    public event EventHandler<EnvironmentState>? StateChanged;
    public event EventHandler<string>? ErrorOccurred;

    public EnvironmentState State => _state;
    public NetworkAdapterInfo? UsbWifiAdapter => _usbWifiAdapter;
    public NetworkAdapterInfo? BuiltInWifiAdapter => _builtInWifiAdapter;

    public VirtualEnvironmentManager()
    {
        _adapterManager = new AdapterManager();
        _processGroupController = new ProcessGroupController("WifiVirtualEnv_JobObject");
        _networkIsolationEngine = new NetworkIsolationEngine();
    }

    /// <summary>
    /// Initializes the virtual environment with the selected USB Wi-Fi adapter
    /// </summary>
    public void Initialize(NetworkAdapterInfo usbWifiAdapter)
    {
        if (_state != EnvironmentState.Stopped)
        {
            throw new InvalidOperationException("Environment is already running");
        }

        _usbWifiAdapter = usbWifiAdapter ?? throw new ArgumentNullException(nameof(usbWifiAdapter));
        _builtInWifiAdapter = _adapterManager.GetBuiltInWifiAdapter();

        try
        {
            // Initialize process group controller
            _processGroupController.Initialize();

            // Initialize network isolation engine
            _networkIsolationEngine.Initialize();

            // Configure network isolation
            uint builtInIndex = _builtInWifiAdapter?.InterfaceIndex ?? 0;
            _networkIsolationEngine.ConfigureIsolation(
                _usbWifiAdapter.InterfaceIndex,
                builtInIndex,
                new List<int>());

            _state = EnvironmentState.Running;
            StateChanged?.Invoke(this, _state);
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Failed to initialize environment: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Launches a process inside the virtual environment
    /// </summary>
    public System.Diagnostics.Process LaunchProcess(string executablePath, string? arguments = null)
    {
        if (_state != EnvironmentState.Running)
        {
            throw new InvalidOperationException("Environment is not running");
        }

        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException("Executable not found", executablePath);
        }

        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = executablePath,
                Arguments = arguments ?? string.Empty,
                UseShellExecute = false
            };

            var process = System.Diagnostics.Process.Start(startInfo);
            if (process == null)
            {
                throw new InvalidOperationException("Failed to start process");
            }

            // Add process to job object
            _processGroupController.AddProcess(process);

            // Update network isolation with new process
            UpdateNetworkIsolation();

            return process;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Failed to launch process: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Gets all running processes in the environment
    /// </summary>
    public List<System.Diagnostics.Process> GetRunningProcesses()
    {
        return _processGroupController.GetProcesses();
    }

    /// <summary>
    /// Pauses the environment (called when USB adapter disconnects)
    /// </summary>
    public void Pause()
    {
        if (_state == EnvironmentState.Running)
        {
            _state = EnvironmentState.Paused;
            StateChanged?.Invoke(this, _state);
        }
    }

    /// <summary>
    /// Resumes the environment (called when USB adapter reconnects)
    /// </summary>
    public void Resume()
    {
        if (_state == EnvironmentState.Paused)
        {
            if (_usbWifiAdapter != null && _adapterManager.IsAdapterConnected(_usbWifiAdapter.InterfaceIndex))
            {
                _state = EnvironmentState.Running;
                StateChanged?.Invoke(this, _state);
            }
        }
    }

    /// <summary>
    /// Stops the environment and terminates all processes
    /// </summary>
    public void Stop()
    {
        if (_state == EnvironmentState.Stopped)
        {
            return;
        }

        try
        {
            _processGroupController.TerminateAllProcesses();
            _state = EnvironmentState.Stopped;
            StateChanged?.Invoke(this, _state);
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Error stopping environment: {ex.Message}");
        }
    }

    /// <summary>
    /// Checks if the USB adapter is still connected
    /// </summary>
    public bool IsUsbAdapterConnected()
    {
        if (_usbWifiAdapter == null)
        {
            return false;
        }

        return _adapterManager.IsAdapterConnected(_usbWifiAdapter.InterfaceIndex);
    }

    private void UpdateNetworkIsolation()
    {
        var processIds = _processGroupController.GetProcessIds();
        _networkIsolationEngine.UpdateEnvironmentProcesses(processIds);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _networkIsolationEngine.Dispose();
        _processGroupController.Dispose();

        _disposed = true;
    }
}
