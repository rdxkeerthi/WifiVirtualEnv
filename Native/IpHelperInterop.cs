using System.Runtime.InteropServices;

namespace WifiVirtualEnv.Native;

/// <summary>
/// P/Invoke declarations for IP Helper APIs
/// </summary>
public static class IpHelperInterop
{
    private const string IphlpapiDll = "iphlpapi.dll";

    #region Structures

    [StructLayout(LayoutKind.Sequential)]
    public struct IP_ADAPTER_ADDRESSES
    {
        public uint Length;
        public uint IfIndex;
        public IntPtr Next;
        public IntPtr AdapterName;
        public IntPtr FirstUnicastAddress;
        public IntPtr FirstAnycastAddress;
        public IntPtr FirstMulticastAddress;
        public IntPtr FirstDnsServerAddress;
        public IntPtr DnsSuffix;
        public IntPtr Description;
        public IntPtr FriendlyName;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] PhysicalAddress;
        public uint PhysicalAddressLength;
        public uint Flags;
        public uint Mtu;
        public uint IfType;
        public uint OperStatus;
        public uint Ipv6IfIndex;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public uint[] ZoneIndices;
        public IntPtr FirstPrefix;
        public ulong TransmitLinkSpeed;
        public ulong ReceiveLinkSpeed;
        public IntPtr FirstWinsServerAddress;
        public IntPtr FirstGatewayAddress;
        public uint Ipv4Metric;
        public uint Ipv6Metric;
        public ulong Luid;
        public IntPtr Dhcpv4Server;
        public uint CompartmentId;
        public Guid NetworkGuid;
        public uint ConnectionType;
        public uint TunnelType;
        public IntPtr Dhcpv6Server;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 130)]
        public byte[] Dhcpv6ClientDuid;
        public uint Dhcpv6ClientDuidLength;
        public uint Dhcpv6Iaid;
        public IntPtr FirstDnsSuffix;
    }

    #endregion

    #region Enums

    public enum IF_OPER_STATUS
    {
        IfOperStatusUp = 1,
        IfOperStatusDown = 2,
        IfOperStatusTesting = 3,
        IfOperStatusUnknown = 4,
        IfOperStatusDormant = 5,
        IfOperStatusNotPresent = 6,
        IfOperStatusLowerLayerDown = 7
    }

    #endregion

    #region Constants

    public const uint GAA_FLAG_INCLUDE_PREFIX = 0x0010;
    public const uint GAA_FLAG_SKIP_ANYCAST = 0x0002;
    public const uint GAA_FLAG_SKIP_MULTICAST = 0x0004;
    public const uint GAA_FLAG_SKIP_DNS_SERVER = 0x0008;

    public const uint ERROR_SUCCESS = 0;
    public const uint ERROR_BUFFER_OVERFLOW = 111;

    // Interface types
    public const uint IF_TYPE_IEEE80211 = 71; // Wireless LAN
    public const uint IF_TYPE_ETHERNET_CSMACD = 6; // Ethernet

    #endregion

    #region API Functions

    [DllImport(IphlpapiDll, SetLastError = true)]
    public static extern uint GetAdaptersAddresses(
        [In] uint Family,
        [In] uint Flags,
        [In] IntPtr Reserved,
        [Out] IntPtr AdapterAddresses,
        [In, Out] ref uint SizePointer);

    #endregion
}
