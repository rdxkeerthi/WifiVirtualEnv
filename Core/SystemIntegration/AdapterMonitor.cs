using WifiVirtualEnv.Core.Network;

namespace WifiVirtualEnv.Core.SystemIntegration;

/// <summary>
/// Monitors network adapter connection state
/// </summary>
public class AdapterMonitor : IDisposable
{
    private readonly AdapterManager _adapterManager;
    private readonly Timer _monitorTimer;
    private uint _monitoredInterfaceIndex;
    private bool _lastKnownState;
    private bool _disposed;

    public event EventHandler? AdapterDisconnected;
    public event EventHandler? AdapterReconnected;

    public AdapterMonitor(AdapterManager adapterManager)
    {
        _adapterManager = adapterManager ?? throw new ArgumentNullException(nameof(adapterManager));
        _monitorTimer = new Timer(CheckAdapterState, null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>
    /// Starts monitoring the specified adapter
    /// </summary>
    public void StartMonitoring(uint interfaceIndex)
    {
        _monitoredInterfaceIndex = interfaceIndex;
        _lastKnownState = _adapterManager.IsAdapterConnected(interfaceIndex);
        
        // Check every 2 seconds
        _monitorTimer.Change(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
    }

    /// <summary>
    /// Stops monitoring
    /// </summary>
    public void StopMonitoring()
    {
        _monitorTimer.Change(Timeout.Infinite, Timeout.Infinite);
    }

    private void CheckAdapterState(object? state)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            bool currentState = _adapterManager.IsAdapterConnected(_monitoredInterfaceIndex);

            if (currentState != _lastKnownState)
            {
                if (currentState)
                {
                    // Adapter reconnected
                    AdapterReconnected?.Invoke(this, EventArgs.Empty);
                }
                else
                {
                    // Adapter disconnected
                    AdapterDisconnected?.Invoke(this, EventArgs.Empty);
                }

                _lastKnownState = currentState;
            }
        }
        catch
        {
            // Ignore errors
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _monitorTimer.Dispose();
        _disposed = true;
    }
}
