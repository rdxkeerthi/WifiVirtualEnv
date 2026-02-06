using System.Runtime.InteropServices;

namespace WifiVirtualEnv.Native;

/// <summary>
/// P/Invoke declarations for Windows Filtering Platform (WFP) APIs
/// </summary>
public static class WfpInterop
{
    private const string FwpuClntDll = "fwpuclnt.dll";

    #region Structures

    [StructLayout(LayoutKind.Sequential)]
    public struct FWPM_SESSION0
    {
        public Guid sessionKey;
        public FWPM_DISPLAY_DATA0 displayData;
        public uint flags;
        public uint txnWaitTimeoutInMSec;
        public uint processId;
        public IntPtr sid;
        public IntPtr username;
        public bool kernelMode;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct FWPM_DISPLAY_DATA0
    {
        public string? name;
        public string? description;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FWPM_SUBLAYER0
    {
        public Guid subLayerKey;
        public FWPM_DISPLAY_DATA0 displayData;
        public ushort flags;
        public IntPtr providerKey;
        public FWP_BYTE_BLOB providerData;
        public ushort weight;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FWP_BYTE_BLOB
    {
        public uint size;
        public IntPtr data;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FWPM_FILTER0
    {
        public Guid filterKey;
        public FWPM_DISPLAY_DATA0 displayData;
        public uint flags;
        public IntPtr providerKey;
        public FWP_BYTE_BLOB providerData;
        public Guid layerKey;
        public Guid subLayerKey;
        public FWP_VALUE0 weight;
        public uint numFilterConditions;
        public IntPtr filterCondition;
        public IntPtr action;
        public ulong context;
        public IntPtr providerContextKey;
        public Guid reserved;
        public ulong filterId;
        public FWP_VALUE0 effectiveWeight;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FWP_VALUE0
    {
        public FWP_DATA_TYPE type;
        public FWP_VALUE0_UNION value;
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct FWP_VALUE0_UNION
    {
        [FieldOffset(0)] public byte uint8;
        [FieldOffset(0)] public ushort uint16;
        [FieldOffset(0)] public uint uint32;
        [FieldOffset(0)] public ulong uint64;
        [FieldOffset(0)] public long int64;
        [FieldOffset(0)] public IntPtr byteBlob;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FWPM_FILTER_CONDITION0
    {
        public Guid fieldKey;
        public FWP_MATCH_TYPE matchType;
        public FWP_CONDITION_VALUE0 conditionValue;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FWP_CONDITION_VALUE0
    {
        public FWP_DATA_TYPE type;
        public FWP_CONDITION_VALUE0_UNION value;
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct FWP_CONDITION_VALUE0_UNION
    {
        [FieldOffset(0)] public byte uint8;
        [FieldOffset(0)] public ushort uint16;
        [FieldOffset(0)] public uint uint32;
        [FieldOffset(0)] public ulong uint64;
        [FieldOffset(0)] public IntPtr byteBlob;
        [FieldOffset(0)] public IntPtr sid;
    }

    #endregion

    #region Enums

    public enum FWP_DATA_TYPE
    {
        FWP_EMPTY = 0,
        FWP_UINT8 = 1,
        FWP_UINT16 = 2,
        FWP_UINT32 = 3,
        FWP_UINT64 = 4,
        FWP_INT8 = 5,
        FWP_INT16 = 6,
        FWP_INT32 = 7,
        FWP_INT64 = 8,
        FWP_FLOAT = 9,
        FWP_DOUBLE = 10,
        FWP_BYTE_ARRAY16_TYPE = 11,
        FWP_BYTE_BLOB_TYPE = 12,
        FWP_SID = 13,
        FWP_SECURITY_DESCRIPTOR_TYPE = 14,
        FWP_TOKEN_INFORMATION_TYPE = 15,
        FWP_TOKEN_ACCESS_INFORMATION_TYPE = 16,
        FWP_UNICODE_STRING_TYPE = 17,
        FWP_BYTE_ARRAY6_TYPE = 18,
    }

    public enum FWP_MATCH_TYPE
    {
        FWP_MATCH_EQUAL = 0,
        FWP_MATCH_GREATER = 1,
        FWP_MATCH_LESS = 2,
        FWP_MATCH_GREATER_OR_EQUAL = 3,
        FWP_MATCH_LESS_OR_EQUAL = 4,
        FWP_MATCH_RANGE = 5,
        FWP_MATCH_FLAGS_ALL_SET = 6,
        FWP_MATCH_FLAGS_ANY_SET = 7,
        FWP_MATCH_FLAGS_NONE_SET = 8,
        FWP_MATCH_EQUAL_CASE_INSENSITIVE = 9,
        FWP_MATCH_NOT_EQUAL = 10,
    }

    public enum FWP_ACTION_TYPE
    {
        FWP_ACTION_BLOCK = 0x00000001,
        FWP_ACTION_PERMIT = 0x00000002,
        FWP_ACTION_CALLOUT_TERMINATING = 0x00000003,
        FWP_ACTION_CALLOUT_INSPECTION = 0x00000004,
        FWP_ACTION_CALLOUT_UNKNOWN = 0x00000005,
    }

    #endregion

    #region Constants

    // Layer GUIDs
    public static readonly Guid FWPM_LAYER_ALE_AUTH_CONNECT_V4 = new("c38d57d1-05a7-4c33-904f-7fbceee60e82");
    public static readonly Guid FWPM_LAYER_ALE_AUTH_CONNECT_V6 = new("4a72393b-319f-44bc-84c3-ba54dcb3b6b4");

    // Condition field GUIDs
    public static readonly Guid FWPM_CONDITION_IP_LOCAL_INTERFACE = new("4cd62a49-59c3-4969-b7f3-bda5d32890a4");
    public static readonly Guid FWPM_CONDITION_ALE_APP_ID = new("d78e1e87-8644-4ea5-9437-d809ecefc971");

    // Session flags
    public const uint FWPM_SESSION_FLAG_DYNAMIC = 0x00000001;

    #endregion

    #region API Functions

    [DllImport(FwpuClntDll, CallingConvention = CallingConvention.StdCall)]
    public static extern uint FwpmEngineOpen0(
        [In, Optional] string? serverName,
        [In] uint authnService,
        [In, Optional] IntPtr authIdentity,
        [In, Optional] ref FWPM_SESSION0 session,
        [Out] out IntPtr engineHandle);

    [DllImport(FwpuClntDll, CallingConvention = CallingConvention.StdCall)]
    public static extern uint FwpmEngineClose0([In] IntPtr engineHandle);

    [DllImport(FwpuClntDll, CallingConvention = CallingConvention.StdCall)]
    public static extern uint FwpmSubLayerAdd0(
        [In] IntPtr engineHandle,
        [In] ref FWPM_SUBLAYER0 subLayer,
        [In, Optional] IntPtr sd);

    [DllImport(FwpuClntDll, CallingConvention = CallingConvention.StdCall)]
    public static extern uint FwpmSubLayerDeleteByKey0(
        [In] IntPtr engineHandle,
        [In] ref Guid key);

    [DllImport(FwpuClntDll, CallingConvention = CallingConvention.StdCall)]
    public static extern uint FwpmFilterAdd0(
        [In] IntPtr engineHandle,
        [In] ref FWPM_FILTER0 filter,
        [In, Optional] IntPtr sd,
        [Out] out ulong id);

    [DllImport(FwpuClntDll, CallingConvention = CallingConvention.StdCall)]
    public static extern uint FwpmFilterDeleteById0(
        [In] IntPtr engineHandle,
        [In] ulong id);

    [DllImport(FwpuClntDll, CallingConvention = CallingConvention.StdCall)]
    public static extern uint FwpmTransactionBegin0(
        [In] IntPtr engineHandle,
        [In] uint flags);

    [DllImport(FwpuClntDll, CallingConvention = CallingConvention.StdCall)]
    public static extern uint FwpmTransactionCommit0([In] IntPtr engineHandle);

    [DllImport(FwpuClntDll, CallingConvention = CallingConvention.StdCall)]
    public static extern uint FwpmTransactionAbort0([In] IntPtr engineHandle);

    #endregion
}
