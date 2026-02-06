using System.IO;
using System.Text.Json;

namespace WifiVirtualEnv.Core.Apps;

/// <summary>
/// Installed application information
/// </summary>
public class InstalledApp
{
    public required string Name { get; set; }
    public required string ExecutablePath { get; set; }
    public required string InstallDate { get; set; }
    public string? IconPath { get; set; }
}

/// <summary>
/// Manages application installation inside the virtual environment
/// </summary>
public class AppInstaller
{
    private readonly string _appsDirectory;
    private readonly string _registryPath;
    private List<InstalledApp> _installedApps = new();

    public IReadOnlyList<InstalledApp> InstalledApps => _installedApps.AsReadOnly();

    public AppInstaller()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _appsDirectory = Path.Combine(localAppData, "WifiVirtualEnv", "Apps");
        _registryPath = Path.Combine(localAppData, "WifiVirtualEnv", "installed_apps.json");

        Directory.CreateDirectory(_appsDirectory);
        LoadInstalledApps();
    }

    /// <summary>
    /// Installs an application inside the environment
    /// </summary>
    public async Task<InstalledApp> InstallApplication(string installerPath, string appName)
    {
        if (!File.Exists(installerPath))
        {
            throw new FileNotFoundException("Installer not found", installerPath);
        }

        var extension = Path.GetExtension(installerPath).ToLowerInvariant();
        if (extension != ".exe" && extension != ".msi")
        {
            throw new NotSupportedException("Only EXE and MSI installers are supported");
        }

        // Create app-specific directory
        var appDirectory = Path.Combine(_appsDirectory, SanitizeFileName(appName));
        Directory.CreateDirectory(appDirectory);

        // For portable apps (EXE), copy to app directory
        string executablePath;
        if (extension == ".exe")
        {
            executablePath = Path.Combine(appDirectory, Path.GetFileName(installerPath));
            File.Copy(installerPath, executablePath, true);
        }
        else
        {
            // For MSI, we would need to run the installer
            // For simplicity, we'll just track the original path
            executablePath = installerPath;
        }

        var installedApp = new InstalledApp
        {
            Name = appName,
            ExecutablePath = executablePath,
            InstallDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        _installedApps.Add(installedApp);
        await SaveInstalledApps();

        return installedApp;
    }

    /// <summary>
    /// Uninstalls an application
    /// </summary>
    public async Task UninstallApplication(InstalledApp app)
    {
        _installedApps.Remove(app);
        await SaveInstalledApps();

        // Try to delete app directory
        try
        {
            var appDirectory = Path.GetDirectoryName(app.ExecutablePath);
            if (appDirectory != null && Directory.Exists(appDirectory))
            {
                Directory.Delete(appDirectory, true);
            }
        }
        catch
        {
            // Ignore errors
        }
    }

    /// <summary>
    /// Gets an installed app by name
    /// </summary>
    public InstalledApp? GetInstalledApp(string name)
    {
        return _installedApps.FirstOrDefault(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private void LoadInstalledApps()
    {
        if (File.Exists(_registryPath))
        {
            try
            {
                var json = File.ReadAllText(_registryPath);
                _installedApps = JsonSerializer.Deserialize<List<InstalledApp>>(json) ?? new List<InstalledApp>();
            }
            catch
            {
                _installedApps = new List<InstalledApp>();
            }
        }
    }

    private async Task SaveInstalledApps()
    {
        var json = JsonSerializer.Serialize(_installedApps, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_registryPath, json);
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Join("_", fileName.Split(invalid, StringSplitOptions.RemoveEmptyEntries));
    }
}
