using WifiVirtualEnv.Core.Apps;
using System.IO;

namespace WifiVirtualEnv.Core.Apps;

/// <summary>
/// Launches applications inside the virtual environment
/// </summary>
public class AppLauncher
{
    private readonly VirtualEnvironmentManager _environmentManager;
    private readonly AppInstaller _appInstaller;

    public AppLauncher(VirtualEnvironmentManager environmentManager, AppInstaller appInstaller)
    {
        _environmentManager = environmentManager ?? throw new ArgumentNullException(nameof(environmentManager));
        _appInstaller = appInstaller ?? throw new ArgumentNullException(nameof(appInstaller));
    }

    /// <summary>
    /// Launches an installed application inside the virtual environment
    /// </summary>
    public System.Diagnostics.Process LaunchApp(string appName, string? arguments = null)
    {
        var app = _appInstaller.GetInstalledApp(appName);
        if (app == null)
        {
            throw new InvalidOperationException($"Application '{appName}' is not installed");
        }

        return LaunchApp(app, arguments);
    }

    /// <summary>
    /// Launches an installed application inside the virtual environment
    /// </summary>
    public System.Diagnostics.Process LaunchApp(InstalledApp app, string? arguments = null)
    {
        if (app == null)
        {
            throw new ArgumentNullException(nameof(app));
        }

        if (!File.Exists(app.ExecutablePath))
        {
            throw new FileNotFoundException($"Application executable not found: {app.ExecutablePath}");
        }

        return _environmentManager.LaunchProcess(app.ExecutablePath, arguments);
    }

    /// <summary>
    /// Launches any executable inside the virtual environment
    /// </summary>
    public System.Diagnostics.Process LaunchExecutable(string executablePath, string? arguments = null)
    {
        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException("Executable not found", executablePath);
        }

        return _environmentManager.LaunchProcess(executablePath, arguments);
    }
}
