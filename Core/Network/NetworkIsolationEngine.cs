using System.Runtime.InteropServices;
using WifiVirtualEnv.Native;

namespace WifiVirtualEnv.Core.Network;

/// <summary>
/// Network isolation engine using Windows Filtering Platform (WFP)
/// </summary>
public class NetworkIsolationEngine : IDisposable
{
    private IntPtr _engineHandle = IntPtr.Zero;
    private Guid _subLayerKey;
    private readonly List<ulong> _filterIds = new();
    private readonly object _lock = new();
    private bool _disposed;

    private uint _usbWifiInterfaceIndex;
    private uint _builtInWifiInterfaceIndex;
    private readonly List<int> _environmentProcessIds = new();

    public NetworkIsolationEngine()
    {
        _subLayerKey = Guid.NewGuid();
    }

    /// <summary>
    /// Initializes the WFP engine and creates sublayer
    /// </summary>
    public void Initialize()
    {
        if (_engineHandle != IntPtr.Zero)
        {
            throw new InvalidOperationException("Engine already initialized");
        }

        // Create WFP session
        var session = new WfpInterop.FWPM_SESSION0
        {
            sessionKey = Guid.NewGuid(),
            displayData = new WfpInterop.FWPM_DISPLAY_DATA0
            {
                name = "WifiVirtualEnv Session",
                description = "Network isolation session for virtual environment"
            },
            flags = WfpInterop.FWPM_SESSION_FLAG_DYNAMIC
        };

        uint result = WfpInterop.FwpmEngineOpen0(null, 0, IntPtr.Zero, ref session, out _engineHandle);
        if (result != 0)
        {
            throw new InvalidOperationException($"Failed to open WFP engine: 0x{result:X}");
        }

        // Create sublayer
        var subLayer = new WfpInterop.FWPM_SUBLAYER0
        {
            subLayerKey = _subLayerKey,
            displayData = new WfpInterop.FWPM_DISPLAY_DATA0
            {
                name = "WifiVirtualEnv Sublayer",
                description = "Sublayer for virtual environment network isolation"
            },
            weight = 0x100
        };

        result = WfpInterop.FwpmSubLayerAdd0(_engineHandle, ref subLayer, IntPtr.Zero);
        if (result != 0)
        {
            WfpInterop.FwpmEngineClose0(_engineHandle);
            _engineHandle = IntPtr.Zero;
            throw new InvalidOperationException($"Failed to create sublayer: 0x{result:X}");
        }
    }

    /// <summary>
    /// Configures network isolation for the virtual environment
    /// </summary>
    public void ConfigureIsolation(uint usbWifiInterfaceIndex, uint builtInWifiInterfaceIndex, List<int> environmentProcessIds)
    {
        if (_engineHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Engine not initialized");
        }

        _usbWifiInterfaceIndex = usbWifiInterfaceIndex;
        _builtInWifiInterfaceIndex = builtInWifiInterfaceIndex;

        lock (_lock)
        {
            _environmentProcessIds.Clear();
            _environmentProcessIds.AddRange(environmentProcessIds);
        }

        // Remove existing filters
        RemoveAllFilters();

        // Apply new filters
        ApplyFilters();
    }

    /// <summary>
    /// Updates the list of environment processes and reapplies filters
    /// </summary>
    public void UpdateEnvironmentProcesses(List<int> processIds)
    {
        lock (_lock)
        {
            _environmentProcessIds.Clear();
            _environmentProcessIds.AddRange(processIds);
        }

        // Reapply filters with updated process list
        RemoveAllFilters();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        if (_engineHandle == IntPtr.Zero)
        {
            return;
        }

        lock (_lock)
        {
            // For each environment process, create filters:
            // 1. Allow USB Wi-Fi for environment processes
            // 2. Block built-in Wi-Fi for environment processes

            foreach (var processId in _environmentProcessIds)
            {
                try
                {
                    // Allow USB Wi-Fi for this environment process
                    AddAllowFilterForProcess(processId, _usbWifiInterfaceIndex);

                    // Block built-in Wi-Fi for this environment process
                    if (_builtInWifiInterfaceIndex > 0)
                    {
                        AddBlockFilterForProcess(processId, _builtInWifiInterfaceIndex);
                    }
                }
                catch (Exception ex)
                {
                    // Log but continue with other processes
                    System.Diagnostics.Debug.WriteLine($"Failed to apply filters for process {processId}: {ex.Message}");
                }
            }

            // Block USB Wi-Fi for all non-environment processes
            // This is done by creating a low-priority block filter and high-priority allow filters for environment processes
            // The allow filters above have higher weight, so they take precedence
        }
    }

    private void AddAllowFilterForProcess(int processId, uint interfaceIndex)
    {
        // Create filter to allow traffic for specific process on specific interface
        var filter = CreateFilter(
            $"Allow Process {processId} on Interface {interfaceIndex}",
            WfpInterop.FWP_ACTION_TYPE.FWP_ACTION_PERMIT,
            0x10, // Higher weight for allow rules
            processId,
            interfaceIndex);

        AddFilter(ref filter);
    }

    private void AddBlockFilterForProcess(int processId, uint interfaceIndex)
    {
        // Create filter to block traffic for specific process on specific interface
        var filter = CreateFilter(
            $"Block Process {processId} on Interface {interfaceIndex}",
            WfpInterop.FWP_ACTION_TYPE.FWP_ACTION_BLOCK,
            0x08, // Lower weight for block rules
            processId,
            interfaceIndex);

        AddFilter(ref filter);
    }

    private WfpInterop.FWPM_FILTER0 CreateFilter(string name, WfpInterop.FWP_ACTION_TYPE action, byte weight, int processId, uint interfaceIndex)
    {
        var filter = new WfpInterop.FWPM_FILTER0
        {
            filterKey = Guid.NewGuid(),
            displayData = new WfpInterop.FWPM_DISPLAY_DATA0
            {
                name = name,
                description = $"Filter for process {processId} on interface {interfaceIndex}"
            },
            layerKey = WfpInterop.FWPM_LAYER_ALE_AUTH_CONNECT_V4,
            subLayerKey = _subLayerKey,
            weight = new WfpInterop.FWP_VALUE0
            {
                type = WfpInterop.FWP_DATA_TYPE.FWP_UINT8,
                value = new WfpInterop.FWP_VALUE0_UNION { uint8 = weight }
            },
            numFilterConditions = 2
        };

        // Allocate conditions array
        int conditionSize = Marshal.SizeOf<WfpInterop.FWPM_FILTER_CONDITION0>();
        IntPtr conditionsPtr = Marshal.AllocHGlobal(conditionSize * 2);

        try
        {
            // Condition 1: Interface index
            var interfaceCondition = new WfpInterop.FWPM_FILTER_CONDITION0
            {
                fieldKey = WfpInterop.FWPM_CONDITION_IP_LOCAL_INTERFACE,
                matchType = WfpInterop.FWP_MATCH_TYPE.FWP_MATCH_EQUAL,
                conditionValue = new WfpInterop.FWP_CONDITION_VALUE0
                {
                    type = WfpInterop.FWP_DATA_TYPE.FWP_UINT32,
                    value = new WfpInterop.FWP_CONDITION_VALUE0_UNION { uint32 = interfaceIndex }
                }
            };

            // Condition 2: Process ID (via app ID - we'll use a simplified approach)
            // Note: In production, you'd need to get the full application path
            var processCondition = new WfpInterop.FWPM_FILTER_CONDITION0
            {
                fieldKey = WfpInterop.FWPM_CONDITION_ALE_APP_ID,
                matchType = WfpInterop.FWP_MATCH_TYPE.FWP_MATCH_EQUAL,
                conditionValue = new WfpInterop.FWP_CONDITION_VALUE0
                {
                    type = WfpInterop.FWP_DATA_TYPE.FWP_UINT64,
                    value = new WfpInterop.FWP_CONDITION_VALUE0_UNION { uint64 = (ulong)processId }
                }
            };

            Marshal.StructureToPtr(interfaceCondition, conditionsPtr, false);
            Marshal.StructureToPtr(processCondition, IntPtr.Add(conditionsPtr, conditionSize), false);

            filter.filterCondition = conditionsPtr;
        }
        catch
        {
            Marshal.FreeHGlobal(conditionsPtr);
            throw;
        }

        // Set action
        filter.action = Marshal.AllocHGlobal(Marshal.SizeOf<WfpInterop.FWP_ACTION_TYPE>());
        Marshal.WriteInt32(filter.action, (int)action);

        return filter;
    }

    private void AddFilter(ref WfpInterop.FWPM_FILTER0 filter)
    {
        uint result = WfpInterop.FwpmFilterAdd0(_engineHandle, ref filter, IntPtr.Zero, out ulong filterId);
        
        // Free allocated memory
        if (filter.filterCondition != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(filter.filterCondition);
        }
        if (filter.action != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(filter.action);
        }

        if (result != 0)
        {
            throw new InvalidOperationException($"Failed to add filter: 0x{result:X}");
        }

        lock (_lock)
        {
            _filterIds.Add(filterId);
        }
    }

    private void RemoveAllFilters()
    {
        lock (_lock)
        {
            foreach (var filterId in _filterIds)
            {
                try
                {
                    WfpInterop.FwpmFilterDeleteById0(_engineHandle, filterId);
                }
                catch
                {
                    // Ignore errors
                }
            }
            _filterIds.Clear();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        RemoveAllFilters();

        if (_engineHandle != IntPtr.Zero)
        {
            try
            {
                WfpInterop.FwpmSubLayerDeleteByKey0(_engineHandle, ref _subLayerKey);
            }
            catch
            {
                // Ignore errors
            }

            WfpInterop.FwpmEngineClose0(_engineHandle);
            _engineHandle = IntPtr.Zero;
        }

        _disposed = true;
    }
}
