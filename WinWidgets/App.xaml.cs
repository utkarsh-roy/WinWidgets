using System.Configuration;
using System.Data;
using System.Windows;

namespace WinWidgets;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        try
        {
            MainWindow clockWindow = new MainWindow();
            clockWindow.Show();

            CalendarWindow calendarWindow = new CalendarWindow();
            calendarWindow.Show();

            WeatherWindow weatherWindow = new WeatherWindow();
            weatherWindow.Show();

            NotesWindow notesWindow = new NotesWindow();
            notesWindow.Show();

            // PlayerWindow playerWindow = new PlayerWindow();
            // playerWindow.Show();

            ControlWindow controlWindow = new ControlWindow();
            controlWindow.Show();
        }
        catch (Exception ex)
        {
            System.IO.File.WriteAllText("crash_log.txt", ex.ToString());
            MessageBox.Show($"Startup Error: {ex.Message}\nCheck crash_log.txt", "WinWidgets Error");
            Current.Shutdown();
        }
    }

    public App()
    {
        this.DispatcherUnhandledException += (s, e) =>
        {
            System.IO.File.WriteAllText("unhandled_crash.txt", e.Exception.ToString());
            MessageBox.Show($"Unhandled Error: {e.Exception.Message}", "WinWidgets Fatal Error");
            e.Handled = true;
        };
    }
}

