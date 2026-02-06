using System.Diagnostics;
using System.Runtime.InteropServices;
using WifiVirtualEnv.Native;

namespace WifiVirtualEnv.Core.Process;

/// <summary>
/// Manages process groups using Windows Job Objects
/// </summary>
public class ProcessGroupController : IDisposable
{
    private IntPtr _jobHandle = IntPtr.Zero;
    private readonly string _jobName;
    private readonly List<int> _processIds = new();
    private readonly object _lock = new();
    private bool _disposed;

    public ProcessGroupController(string jobName)
    {
        _jobName = jobName;
    }

    /// <summary>
    /// Initializes the job object
    /// </summary>
    public void Initialize()
    {
        if (_jobHandle != IntPtr.Zero)
        {
            throw new InvalidOperationException("Job object already initialized");
        }

        // Create job object
        _jobHandle = JobObjectInterop.CreateJobObject(IntPtr.Zero, _jobName);
        if (_jobHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException($"Failed to create job object: {Marshal.GetLastWin32Error()}");
        }

        // Configure job limits
        var extendedInfo = new JobObjectInterop.JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            BasicLimitInformation = new JobObjectInterop.JOBOBJECT_BASIC_LIMIT_INFORMATION
            {
                LimitFlags = JobObjectInterop.JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
            }
        };

        int length = Marshal.SizeOf(typeof(JobObjectInterop.JOBOBJECT_EXTENDED_LIMIT_INFORMATION));
        IntPtr extendedInfoPtr = Marshal.AllocHGlobal(length);

        try
        {
            Marshal.StructureToPtr(extendedInfo, extendedInfoPtr, false);

            if (!JobObjectInterop.SetInformationJobObject(
                _jobHandle,
                JobObjectInterop.JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation,
                extendedInfoPtr,
                (uint)length))
            {
                throw new InvalidOperationException($"Failed to set job object limits: {Marshal.GetLastWin32Error()}");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(extendedInfoPtr);
        }
    }

    /// <summary>
    /// Adds a process to the job object
    /// </summary>
    public void AddProcess(int processId)
    {
        if (_jobHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Job object not initialized");
        }

        IntPtr processHandle = IntPtr.Zero;

        try
        {
            processHandle = JobObjectInterop.OpenProcess(
                JobObjectInterop.PROCESS_SET_QUOTA | JobObjectInterop.PROCESS_TERMINATE,
                false,
                processId);

            if (processHandle == IntPtr.Zero)
            {
                throw new InvalidOperationException($"Failed to open process {processId}: {Marshal.GetLastWin32Error()}");
            }

            if (!JobObjectInterop.AssignProcessToJobObject(_jobHandle, processHandle))
            {
                throw new InvalidOperationException($"Failed to assign process {processId} to job: {Marshal.GetLastWin32Error()}");
            }

            lock (_lock)
            {
                if (!_processIds.Contains(processId))
                {
                    _processIds.Add(processId);
                }
            }
        }
        finally
        {
            if (processHandle != IntPtr.Zero)
            {
                JobObjectInterop.CloseHandle(processHandle);
            }
        }
    }

    /// <summary>
    /// Adds a process to the job object
    /// </summary>
    public void AddProcess(System.Diagnostics.Process process)
    {
        if (_jobHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Job object not initialized");
        }

        if (!JobObjectInterop.AssignProcessToJobObject(_jobHandle, process.Handle))
        {
            throw new InvalidOperationException($"Failed to assign process {process.Id} to job: {Marshal.GetLastWin32Error()}");
        }

        lock (_lock)
        {
            if (!_processIds.Contains(process.Id))
            {
                _processIds.Add(process.Id);
            }
        }
    }

    /// <summary>
    /// Gets all process IDs in the job
    /// </summary>
    public List<int> GetProcessIds()
    {
        lock (_lock)
        {
            // Remove processes that have exited
            _processIds.RemoveAll(pid =>
            {
                try
                {
                    var proc = System.Diagnostics.Process.GetProcessById(pid);
                    return proc.HasExited;
                }
                catch
                {
                    return true; // Process doesn't exist
                }
            });

            return new List<int>(_processIds);
        }
    }

    /// <summary>
    /// Gets all running processes in the job
    /// </summary>
    public List<System.Diagnostics.Process> GetProcesses()
    {
        var processes = new List<System.Diagnostics.Process>();
        var pids = GetProcessIds();

        foreach (var pid in pids)
        {
            try
            {
                var proc = System.Diagnostics.Process.GetProcessById(pid);
                if (!proc.HasExited)
                {
                    processes.Add(proc);
                }
            }
            catch
            {
                // Process may have exited
            }
        }

        return processes;
    }

    /// <summary>
    /// Terminates all processes in the job
    /// </summary>
    public void TerminateAllProcesses()
    {
        var processes = GetProcesses();
        foreach (var proc in processes)
        {
            try
            {
                if (!proc.HasExited)
                {
                    proc.Kill();
                }
            }
            catch
            {
                // Ignore errors
            }
        }

        lock (_lock)
        {
            _processIds.Clear();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_jobHandle != IntPtr.Zero)
        {
            // Closing the job handle will terminate all processes due to JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
            JobObjectInterop.CloseHandle(_jobHandle);
            _jobHandle = IntPtr.Zero;
        }

        lock (_lock)
        {
            _processIds.Clear();
        }

        _disposed = true;
    }
}
