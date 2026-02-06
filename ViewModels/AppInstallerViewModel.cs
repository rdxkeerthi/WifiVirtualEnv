using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.Win32;
using WifiVirtualEnv.Core.Apps;

namespace WifiVirtualEnv.ViewModels;

/// <summary>
/// ViewModel for application installer
/// </summary>
public class AppInstallerViewModel : ViewModelBase
{
    private readonly AppInstaller _appInstaller;
    private readonly MainViewModel _mainViewModel;
    
    private string _selectedInstallerPath = string.Empty;
    private string _appName = string.Empty;
    private bool _isInstalling;

    public string SelectedInstallerPath
    {
        get => _selectedInstallerPath;
        set => SetProperty(ref _selectedInstallerPath, value);
    }

    public string AppName
    {
        get => _appName;
        set
        {
            if (SetProperty(ref _appName, value))
            {
                ((RelayCommand)InstallCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsInstalling
    {
        get => _isInstalling;
        set => SetProperty(ref _isInstalling, value);
    }

    public ObservableCollection<InstalledApp> InstalledApps { get; } = new();

    public ICommand BrowseInstallerCommand { get; }
    public ICommand InstallCommand { get; }
    public ICommand UninstallCommand { get; }

    public AppInstallerViewModel(AppInstaller appInstaller, MainViewModel mainViewModel)
    {
        _appInstaller = appInstaller ?? throw new ArgumentNullException(nameof(appInstaller));
        _mainViewModel = mainViewModel ?? throw new ArgumentNullException(nameof(mainViewModel));

        BrowseInstallerCommand = new RelayCommand(_ => BrowseInstaller());
        InstallCommand = new RelayCommand(_ => InstallApp(), _ => CanInstall());
        UninstallCommand = new RelayCommand(app => UninstallApp(app as InstalledApp));

        RefreshInstalledApps();
    }

    private void BrowseInstaller()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Executable Files (*.exe)|*.exe|MSI Installers (*.msi)|*.msi|All Files (*.*)|*.*",
            Title = "Select Application Installer"
        };

        if (dialog.ShowDialog() == true)
        {
            SelectedInstallerPath = dialog.FileName;
            
            // Auto-populate app name from file name
            if (string.IsNullOrWhiteSpace(AppName))
            {
                AppName = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName);
            }
        }
    }

    private bool CanInstall()
    {
        return !string.IsNullOrWhiteSpace(SelectedInstallerPath) &&
               !string.IsNullOrWhiteSpace(AppName) &&
               !IsInstalling;
    }

    private async void InstallApp()
    {
        if (!CanInstall())
        {
            return;
        }

        IsInstalling = true;
        _mainViewModel.StatusMessage = $"Installing {AppName}...";

        try
        {
            await _appInstaller.InstallApplication(SelectedInstallerPath, AppName);
            RefreshInstalledApps();
            
            SelectedInstallerPath = string.Empty;
            AppName = string.Empty;
            
            _mainViewModel.StatusMessage = "Application installed successfully";
        }
        catch (Exception ex)
        {
            _mainViewModel.StatusMessage = $"Installation failed: {ex.Message}";
        }
        finally
        {
            IsInstalling = false;
        }
    }

    private async void UninstallApp(InstalledApp? app)
    {
        if (app == null)
        {
            return;
        }

        try
        {
            await _appInstaller.UninstallApplication(app);
            RefreshInstalledApps();
            _mainViewModel.StatusMessage = $"Uninstalled {app.Name}";
        }
        catch (Exception ex)
        {
            _mainViewModel.StatusMessage = $"Uninstall failed: {ex.Message}";
        }
    }

    private void RefreshInstalledApps()
    {
        InstalledApps.Clear();
        foreach (var app in _appInstaller.InstalledApps)
        {
            InstalledApps.Add(app);
        }
    }
}
