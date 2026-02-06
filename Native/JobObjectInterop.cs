using System.Runtime.InteropServices;

namespace WifiVirtualEnv.Native;

/// <summary>
/// P/Invoke declarations for Windows Job Object APIs
/// </summary>
public static class JobObjectInterop
{
    private const string Kernel32Dll = "kernel32.dll";

    #region Structures

    [StructLayout(LayoutKind.Sequential)]
    public struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct IO_COUNTERS
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryUsed;
        public UIntPtr PeakJobMemoryUsed;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SECURITY_ATTRIBUTES
    {
        public int nLength;
        public IntPtr lpSecurityDescriptor;
        public int bInheritHandle;
    }

    #endregion

    #region Enums

    public enum JOBOBJECTINFOCLASS
    {
        JobObjectBasicLimitInformation = 2,
        JobObjectExtendedLimitInformation = 9,
    }

    #endregion

    #region Constants

    // Job object limit flags
    public const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x00002000;
    public const uint JOB_OBJECT_LIMIT_BREAKAWAY_OK = 0x00000800;
    public const uint JOB_OBJECT_LIMIT_SILENT_BREAKAWAY_OK = 0x00001000;

    // Process access rights
    public const uint PROCESS_TERMINATE = 0x0001;
    public const uint PROCESS_SET_QUOTA = 0x0100;
    public const uint PROCESS_ALL_ACCESS = 0x1F0FFF;

    #endregion

    #region API Functions

    [DllImport(Kernel32Dll, SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern IntPtr CreateJobObject(
        [In, Optional] ref SECURITY_ATTRIBUTES lpJobAttributes,
        [In, Optional] string? lpName);

    [DllImport(Kernel32Dll, SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern IntPtr CreateJobObject(
        [In, Optional] IntPtr lpJobAttributes,
        [In, Optional] string? lpName);

    [DllImport(Kernel32Dll, SetLastError = true)]
    public static extern bool AssignProcessToJobObject(
        [In] IntPtr hJob,
        [In] IntPtr hProcess);

    [DllImport(Kernel32Dll, SetLastError = true)]
    public static extern bool SetInformationJobObject(
        [In] IntPtr hJob,
        [In] JOBOBJECTINFOCLASS JobObjectInfoClass,
        [In] IntPtr lpJobObjectInfo,
        [In] uint cbJobObjectInfoLength);

    [DllImport(Kernel32Dll, SetLastError = true)]
    public static extern bool QueryInformationJobObject(
        [In] IntPtr hJob,
        [In] JOBOBJECTINFOCLASS JobObjectInfoClass,
        [Out] IntPtr lpJobObjectInfo,
        [In] uint cbJobObjectInfoLength,
        [Out, Optional] out uint lpReturnLength);

    [DllImport(Kernel32Dll, SetLastError = true)]
    public static extern bool CloseHandle([In] IntPtr hObject);

    [DllImport(Kernel32Dll, SetLastError = true)]
    public static extern IntPtr OpenProcess(
        [In] uint dwDesiredAccess,
        [In] bool bInheritHandle,
        [In] int dwProcessId);

    [DllImport(Kernel32Dll, SetLastError = true)]
    public static extern bool TerminateProcess(
        [In] IntPtr hProcess,
        [In] uint uExitCode);

    [DllImport(Kernel32Dll, SetLastError = true)]
    public static extern IntPtr GetCurrentProcess();

    #endregion
}
