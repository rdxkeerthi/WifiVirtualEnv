using System.Collections.ObjectModel;
using System.Windows.Input;
using WifiVirtualEnv.Core.Network;

namespace WifiVirtualEnv.ViewModels;

/// <summary>
/// ViewModel for adapter selection screen
/// </summary>
public class AdapterSelectionViewModel : ViewModelBase
{
    private readonly AdapterManager _adapterManager;
    private readonly MainViewModel _mainViewModel;
    private NetworkAdapterInfo? _selectedAdapter;

    public ObservableCollection<NetworkAdapterInfo> Adapters { get; } = new();

    public NetworkAdapterInfo? SelectedAdapter
    {
        get => _selectedAdapter;
        set
        {
            if (SetProperty(ref _selectedAdapter, value))
            {
                ((RelayCommand)InitializeEnvironmentCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public ICommand RefreshAdaptersCommand { get; }
    public ICommand InitializeEnvironmentCommand { get; }

    public AdapterSelectionViewModel(AdapterManager adapterManager, MainViewModel mainViewModel)
    {
        _adapterManager = adapterManager ?? throw new ArgumentNullException(nameof(adapterManager));
        _mainViewModel = mainViewModel ?? throw new ArgumentNullException(nameof(mainViewModel));

        RefreshAdaptersCommand = new RelayCommand(_ => RefreshAdapters());
        InitializeEnvironmentCommand = new RelayCommand(_ => InitializeEnvironment(), _ => CanInitializeEnvironment());

        RefreshAdapters();
    }

    private void RefreshAdapters()
    {
        Adapters.Clear();
        
        try
        {
            var adapters = _adapterManager.EnumerateAdapters();
            foreach (var adapter in adapters.OrderByDescending(a => a.IsUsb && a.IsWireless))
            {
                Adapters.Add(adapter);
            }
        }
        catch (Exception ex)
        {
            _mainViewModel.StatusMessage = $"Error enumerating adapters: {ex.Message}";
        }
    }

    private bool CanInitializeEnvironment()
    {
        return SelectedAdapter != null && SelectedAdapter.IsUsb && SelectedAdapter.IsWireless;
    }

    private void InitializeEnvironment()
    {
        if (SelectedAdapter == null)
        {
            return;
        }

        try
        {
            _mainViewModel.DashboardViewModel.Initialize(SelectedAdapter);
            _mainViewModel.StartAdapterMonitoring(SelectedAdapter.InterfaceIndex);
            _mainViewModel.NavigateToDashboard();
        }
        catch (Exception ex)
        {
            _mainViewModel.StatusMessage = $"Failed to initialize environment: {ex.Message}";
        }
    }
}
