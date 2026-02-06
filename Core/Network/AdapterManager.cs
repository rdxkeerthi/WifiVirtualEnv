using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using WifiVirtualEnv.Native;

namespace WifiVirtualEnv.Core.Network;

/// <summary>
/// Network adapter information
/// </summary>
public class NetworkAdapterInfo
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required uint InterfaceIndex { get; init; }
    public required Guid NetworkGuid { get; init; }
    public required bool IsWireless { get; init; }
    public required bool IsUsb { get; init; }
    public required OperationalStatus Status { get; init; }
    public required string PhysicalAddress { get; init; }
    public required uint InterfaceType { get; init; }
}

/// <summary>
/// Manages network adapter enumeration and identification
/// </summary>
public class AdapterManager
{
    /// <summary>
    /// Enumerates all network adapters on the system
    /// </summary>
    public List<NetworkAdapterInfo> EnumerateAdapters()
    {
        var adapters = new List<NetworkAdapterInfo>();

        try
        {
            // Get all network interfaces using .NET API
            var interfaces = NetworkInterface.GetAllNetworkInterfaces();

            // Also get detailed info using IP Helper API
            var detailedAdapters = GetAdaptersUsingIpHelper();

            foreach (var iface in interfaces)
            {
                // Skip loopback and tunnel interfaces
                if (iface.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    iface.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                {
                    continue;
                }

                var ipProps = iface.GetIPProperties();
                var ifaceIndex = GetInterfaceIndex(ipProps);

                // Find matching detailed adapter info
                var detailedInfo = detailedAdapters.FirstOrDefault(a => a.InterfaceIndex == ifaceIndex);

                var isWireless = iface.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;
                var isUsb = IsUsbAdapter(iface.Description);

                adapters.Add(new NetworkAdapterInfo
                {
                    Name = iface.Name,
                    Description = iface.Description,
                    InterfaceIndex = ifaceIndex,
                    NetworkGuid = detailedInfo?.NetworkGuid ?? Guid.Empty,
                    IsWireless = isWireless,
                    IsUsb = isUsb,
                    Status = iface.OperationalStatus,
                    PhysicalAddress = iface.GetPhysicalAddress().ToString(),
                    InterfaceType = detailedInfo?.InterfaceType ?? 0
                });
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to enumerate network adapters", ex);
        }

        return adapters;
    }

    /// <summary>
    /// Gets USB Wi-Fi adapters only
    /// </summary>
    public List<NetworkAdapterInfo> GetUsbWifiAdapters()
    {
        var allAdapters = EnumerateAdapters();
        return allAdapters.Where(a => a.IsUsb && a.IsWireless).ToList();
    }

    /// <summary>
    /// Gets the built-in Wi-Fi adapter (non-USB wireless adapter)
    /// </summary>
    public NetworkAdapterInfo? GetBuiltInWifiAdapter()
    {
        var allAdapters = EnumerateAdapters();
        return allAdapters.FirstOrDefault(a => a.IsWireless && !a.IsUsb);
    }

    /// <summary>
    /// Checks if an adapter is connected and operational
    /// </summary>
    public bool IsAdapterConnected(uint interfaceIndex)
    {
        try
        {
            var adapters = EnumerateAdapters();
            var adapter = adapters.FirstOrDefault(a => a.InterfaceIndex == interfaceIndex);
            return adapter?.Status == OperationalStatus.Up;
        }
        catch
        {
            return false;
        }
    }

    private List<NetworkAdapterInfo> GetAdaptersUsingIpHelper()
    {
        var adapters = new List<NetworkAdapterInfo>();
        uint bufferSize = 15000;
        IntPtr buffer = IntPtr.Zero;

        try
        {
            buffer = Marshal.AllocHGlobal((int)bufferSize);
            uint result = IpHelperInterop.GetAdaptersAddresses(
                0, // AF_UNSPEC
                IpHelperInterop.GAA_FLAG_INCLUDE_PREFIX,
                IntPtr.Zero,
                buffer,
                ref bufferSize);

            if (result == IpHelperInterop.ERROR_BUFFER_OVERFLOW)
            {
                Marshal.FreeHGlobal(buffer);
                buffer = Marshal.AllocHGlobal((int)bufferSize);
                result = IpHelperInterop.GetAdaptersAddresses(
                    0,
                    IpHelperInterop.GAA_FLAG_INCLUDE_PREFIX,
                    IntPtr.Zero,
                    buffer,
                    ref bufferSize);
            }

            if (result != IpHelperInterop.ERROR_SUCCESS)
            {
                return adapters;
            }

            IntPtr current = buffer;
            while (current != IntPtr.Zero)
            {
                var adapter = Marshal.PtrToStructure<IpHelperInterop.IP_ADAPTER_ADDRESSES>(current);
                
                string description = Marshal.PtrToStringUni(adapter.Description) ?? "";
                string friendlyName = Marshal.PtrToStringUni(adapter.FriendlyName) ?? "";

                adapters.Add(new NetworkAdapterInfo
                {
                    Name = friendlyName,
                    Description = description,
                    InterfaceIndex = adapter.IfIndex,
                    NetworkGuid = adapter.NetworkGuid,
                    IsWireless = adapter.IfType == IpHelperInterop.IF_TYPE_IEEE80211,
                    IsUsb = IsUsbAdapter(description),
                    Status = ConvertOperStatus(adapter.OperStatus),
                    PhysicalAddress = BitConverter.ToString(adapter.PhysicalAddress.Take((int)adapter.PhysicalAddressLength).ToArray()),
                    InterfaceType = adapter.IfType
                });

                current = adapter.Next;
            }
        }
        finally
        {
            if (buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        return adapters;
    }

    private static uint GetInterfaceIndex(IPInterfaceProperties props)
    {
        try
        {
            var ipv4Props = props.GetIPv4Properties();
            return (uint)ipv4Props.Index;
        }
        catch
        {
            try
            {
                var ipv6Props = props.GetIPv6Properties();
                return (uint)ipv6Props.Index;
            }
            catch
            {
                return 0;
            }
        }
    }

    private static bool IsUsbAdapter(string description)
    {
        var usbKeywords = new[] { "usb", "802.11", "wireless-n", "wireless-ac", "wireless-ax", "dongle", "tp-link", "netgear", "asus usb" };
        var descLower = description.ToLowerInvariant();
        return usbKeywords.Any(keyword => descLower.Contains(keyword));
    }

    private static OperationalStatus ConvertOperStatus(uint operStatus)
    {
        return operStatus switch
        {
            1 => OperationalStatus.Up,
            2 => OperationalStatus.Down,
            3 => OperationalStatus.Testing,
            5 => OperationalStatus.Dormant,
            6 => OperationalStatus.NotPresent,
            7 => OperationalStatus.LowerLayerDown,
            _ => OperationalStatus.Unknown
        };
    }
}
