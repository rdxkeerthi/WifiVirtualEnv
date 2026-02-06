using System.Security.Principal;

namespace WifiVirtualEnv.Core.SystemIntegration;

/// <summary>
/// Checks and manages administrator privileges
/// </summary>
public static class AdminPrivilegeChecker
{
    /// <summary>
    /// Checks if the current process is running with administrator privileges
    /// </summary>
    public static bool IsRunningAsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Requests UAC elevation by restarting the application
    /// </summary>
    public static void RequestElevation()
    {
        if (IsRunningAsAdministrator())
        {
            return;
        }

        try
        {
            var processInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = Environment.ProcessPath ?? System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName,
                UseShellExecute = true,
                Verb = "runas" // Request elevation
            };

            System.Diagnostics.Process.Start(processInfo);
            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to request administrator privileges", ex);
        }
    }
}
