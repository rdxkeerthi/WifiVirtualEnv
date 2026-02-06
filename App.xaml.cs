using System.Windows;
using WifiVirtualEnv.Core.SystemIntegration;

namespace WifiVirtualEnv;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Check for admin privileges
        if (!AdminPrivilegeChecker.IsRunningAsAdministrator())
        {
            var result = MessageBox.Show(
                "This application requires administrator privileges to function properly.\n\n" +
                "Would you like to restart with administrator privileges?",
                "Administrator Privileges Required",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    AdminPrivilegeChecker.RequestElevation();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Failed to request administrator privileges:\n{ex.Message}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    Shutdown();
                }
            }
            else
            {
                MessageBox.Show(
                    "The application will now exit as it requires administrator privileges.",
                    "Application Exit",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                Shutdown();
            }
        }

        // Set up global exception handling
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var exception = e.ExceptionObject as Exception;
        MessageBox.Show(
            $"An unhandled exception occurred:\n{exception?.Message}",
            "Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"An unhandled exception occurred:\n{e.Exception.Message}",
            "Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
