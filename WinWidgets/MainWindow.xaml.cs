using System;
using System.Text;
using Microsoft.Win32;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace WinWidgets;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private UserControl _currentView;
    private bool _isDarkMode = false; // Default to Light Mode

    public MainWindow()
    {
        InitializeComponent();
        
        // Apply Light Mode initially
        MainBorder.Background = new SolidColorBrush(Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF)); // White with slight transparency
        
        // Default View
        SetView(new Views.ClockHybrid());

        // Timer for clock
        System.Windows.Threading.DispatcherTimer timer = new System.Windows.Threading.DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += Timer_Tick;
        timer.Start();

        // Initial update
        UpdateClock();
        
        Loaded += (s, e) => 
        {
            HideFromTaskbar();
            LoadConfigAndStartup();
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        HideFromTaskbar();
    }
    
    // Explicit HideFromTaskbar helper called from Loaded too
    private void HideFromTaskbar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TOOLWINDOW);
    }

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    private void Timer_Tick(object? sender, EventArgs e)
    {
        UpdateClock();
    }

    private void UpdateClock()
    {
        DateTime now = DateTime.Now;
        if (_currentView is Views.ClockHybrid hybrid) hybrid.UpdateTime(now);
        else if (_currentView is Views.ClockVertical vertical) vertical.UpdateTime(now);
        else if (_currentView is Views.ClockRoman roman) roman.UpdateTime(now);
        else if (_currentView is Views.ClockChronograph chrono) chrono.UpdateTime(now);
        else if (_currentView is Views.ClockSolar solar) solar.UpdateTime(now);
        else if (_currentView is Views.ClockModular modular) modular.UpdateTime(now);
        else if (_currentView is Views.ClockNeon neon) neon.UpdateTime(now);
        else if (_currentView is Views.ClockRadial radial) radial.UpdateTime(now);
        else if (_currentView is Views.ClockTypo typo) typo.UpdateTime(now);
    }

    private void SetView(UserControl view)
    {
        _currentView = view;
        ClockContainer.Content = view;
        UpdateClock();
    }

    private void Style_Hybrid_Click(object sender, RoutedEventArgs e) => SetView(new Views.ClockHybrid());
    private void Style_Vertical_Click(object sender, RoutedEventArgs e) => SetView(new Views.ClockVertical());
    private void Style_Roman_Click(object sender, RoutedEventArgs e) => SetView(new Views.ClockRoman());
    private void Style_Chronograph_Click(object sender, RoutedEventArgs e) => SetView(new Views.ClockChronograph());
    private void Style_Solar_Click(object sender, RoutedEventArgs e) => SetView(new Views.ClockSolar());
    private void Style_Modular_Click(object sender, RoutedEventArgs e) => SetView(new Views.ClockModular());
    private void Style_Neon_Click(object sender, RoutedEventArgs e) => SetView(new Views.ClockNeon());
    private void Style_Radial_Click(object sender, RoutedEventArgs e) => SetView(new Views.ClockRadial());
    private void Style_Typo_Click(object sender, RoutedEventArgs e) => SetView(new Views.ClockTypo());

    private void SetSize_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item && double.TryParse(item.Tag.ToString(), out double size))
        {
            this.Width = size;
            this.Height = size;
        }
    }

    private void DarkMode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem)
        {
            _isDarkMode = menuItem.IsChecked;
            ApplyDarkMode();
        }
    }
    
    private void ApplyDarkMode()
    {
        // Update Main Border Background with Premium iOS-style Styling
        if (_isDarkMode)
        {
            // Matte Black Mode
            MainBorder.Background = new SolidColorBrush(Color.FromArgb(0xF5, 0x1A, 0x1A, 0x1E));
            MainBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(0x40, 0x50, 0x50, 0x55));
            MainBorder.BorderThickness = new Thickness(1);
        }
        else
        {
            // Pure White Mode
            MainBorder.Background = new SolidColorBrush(Color.FromArgb(0xF8, 0xFF, 0xFF, 0xFF));
            MainBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(0x20, 0x00, 0x00, 0x00));
            MainBorder.BorderThickness = new Thickness(0.5);
        }

        // Pass theme to views that support it
        if (_currentView is Views.ClockModular modular)
        {
            modular.SetDarkMode(_isDarkMode);
        }
    }

    private void OpenControl_Click(object sender, RoutedEventArgs e) => new ControlWindow().Show();
    private void OpenNotes_Click(object sender, RoutedEventArgs e) => new NotesWindow().Show();
    private void OpenCalendar_Click(object sender, RoutedEventArgs e) => new CalendarWindow().Show();
    private void OpenWeather_Click(object sender, RoutedEventArgs e) => new WeatherWindow().Show();

    private bool _isLocked = false;
    private void Lock_Checked(object sender, RoutedEventArgs e) => _isLocked = true;
    private void Lock_Unchecked(object sender, RoutedEventArgs e) => _isLocked = false;
    
    private void Startup_Click(object sender, RoutedEventArgs e) => SetStartup(StartupItem.IsChecked);

    private void SetStartup(bool enable)
    {
        try
        {
            string keyName = "ClockWidget";
            string exePath = Environment.ProcessPath ?? System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
            
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
            {
                if (enable) key.SetValue(keyName, $"\"{exePath}\"");
                else key.DeleteValue(keyName, false);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to change startup setting: {ex.Message}");
        }
    }

    private string _configPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinWidgets", "clock_config.json");

    private void SaveConfig()
    {
        try
        {
            var data = new { Top = this.Top, Left = this.Left, Locked = _isLocked, Dark = _isDarkMode, Size = this.Width };
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_configPath));
            System.IO.File.WriteAllText(_configPath, System.Text.Json.JsonSerializer.Serialize(data));
        }
        catch { }
    }

    private void LoadConfigAndStartup()
    {
        try
        {
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                StartupItem.IsChecked = key.GetValue("ClockWidget") != null;

            if (System.IO.File.Exists(_configPath))
            {
                var json = System.IO.File.ReadAllText(_configPath);
                using (var doc = System.Text.Json.JsonDocument.Parse(json))
                {
                    var root = doc.RootElement;
                    if(root.TryGetProperty("Top", out var t)) this.Top = t.GetDouble();
                    if(root.TryGetProperty("Left", out var l)) this.Left = l.GetDouble();
                    if(root.TryGetProperty("Locked", out var lo)) _isLocked = lo.GetBoolean();
                    
                    if(root.TryGetProperty("Size", out var s)) 
                    {
                        this.Width = s.GetDouble();
                        this.Height = this.Width;
                    }

                    if(root.TryGetProperty("Dark", out var d)) 
                    {
                        _isDarkMode = d.GetBoolean();
                        ApplyDarkMode();
                    }
                }
                 
                 // Update Context Menu State
                 foreach(var item in ((ContextMenu)MainBorder.ContextMenu).Items)
                 {
                     if(item is MenuItem mi)
                     {
                         if(mi.Header.ToString() == "Lock Position") mi.IsChecked = _isLocked;
                         if(mi.Header.ToString() == "Dark Mode") mi.IsChecked = _isDarkMode;
                     }
                 }
            }
        }
        catch { }
        
        AnimateEntrance();
    }
    
    private void AnimateEntrance()
    {
        this.Opacity = 1;
        // Animation disabled for compatibility
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        SaveConfig();
        Application.Current.Shutdown();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        SaveConfig();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (!_isLocked) this.DragMove();
    }
}