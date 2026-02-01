using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32; // Standard SystemEvents
using Windows.Devices.Radios;
using Windows.Networking.Connectivity;
using System.Windows.Threading;

namespace WinWidgets;

public partial class ControlWindow : Window
{
    private bool _isLocked = false;
    private Radio? _wifiRadio;
    private Radio? _bluetoothRadio;

    private DispatcherTimer _batteryTimer;

    public ControlWindow()
    {
        InitializeComponent();
        
        LoadConfigAndStartup();

        Application.Current.SessionEnding += (s, e) => SaveConfig();
        this.Closed += (s, e) => SaveConfig();
        // Set default position
        this.Top = 100;
        this.Opacity = 1;
        
        this.MouseLeftButtonDown += (s, e) => { if (!_isLocked) this.DragMove(); };
        Loaded += (s, e) => { HideFromTaskbar(); LoopBattery(); LoadConfigAndStartup(); };

        InitializeRadios();
        
        // Battery Timer (10s interval)
        _batteryTimer = new DispatcherTimer();
        _batteryTimer.Interval = TimeSpan.FromSeconds(10);
        _batteryTimer.Tick += (s, e) => UpdateBatteryUI();
        _batteryTimer.Start();
    }
    
    private void LoopBattery() => UpdateBatteryUI();

    // --- BATTERY LOGIC ---
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    private void UpdateBatteryUI()
    {
        if (GetSystemPowerStatus(out SYSTEM_POWER_STATUS status))
        {
            int percent = status.BatteryLifePercent;
            bool isCharging = status.ACLineStatus == 1;
            
            // Icon Logic
            if (isCharging) BatteryBtn.Tag = FindResource("Icon_Bolt"); // OR Icon_BatteryCharging
            else BatteryBtn.Tag = FindResource("Icon_Battery");

            // Color Logic
            Border bg = BatteryBtn.Template.FindName("Bg", BatteryBtn) as Border;
            if (bg != null)
            {
                 if (isCharging) bg.Background = new SolidColorBrush(Color.FromRgb(46, 204, 113)); // Green Charging
                 else if (percent <= 20) bg.Background = new SolidColorBrush(Color.FromRgb(255, 59, 48)); // Red
                 else if (percent <= 50) bg.Background = new SolidColorBrush(Color.FromRgb(255, 204, 0)); // Yellow
                 else bg.Background = new SolidColorBrush(Color.FromRgb(52, 199, 89)); // Green
            }
            
            // Tooltip or Content?
            BatteryBtn.ToolTip = $"Battery: {percent}%" + (isCharging ? " (Charging)" : "");
        }
    }
    
    private void Battery_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("ms-settings:powersleep") { UseShellExecute = true });
    
    // --- SHARE LOGIC ---
    private void Share_Click(object sender, RoutedEventArgs e) 
    {
        // Try to open Nearby Sharing / Shared Experiences
        // 'ms-settings:crossdevice' (Shared Experiences)
        Process.Start(new ProcessStartInfo("ms-settings:crossdevice") { UseShellExecute = true });
    }

    // --- RADIO LOGIC ---

    private async void InitializeRadios()
    {
        try
        {
            var radios = await Radio.GetRadiosAsync();
            foreach (var radio in radios)
            {
                if (radio.Kind == RadioKind.WiFi) _wifiRadio = radio;
                if (radio.Kind == RadioKind.Bluetooth) _bluetoothRadio = radio;
            }
            UpdateRadioUI();
        }
        catch { }
    }

    private void UpdateRadioUI()
    {
        // Wifi
        if (WifiBtn.Template.FindName("Bg", WifiBtn) is Border wifiBg)
        {
            if (_wifiRadio != null && _wifiRadio.State == RadioState.On)
            {
                wifiBg.Background = new SolidColorBrush(Color.FromRgb(0x00, 0x7A, 0xFF));
            }
            else
            {
                wifiBg.Background = new SolidColorBrush(Color.FromRgb(0x8E, 0x8E, 0x93));
            }
        }
        
        // BT
        if (BtBtn.Template.FindName("Bg", BtBtn) is Border btBg)
        {
            if (_bluetoothRadio != null && _bluetoothRadio.State == RadioState.On)
            {
                btBg.Background = new SolidColorBrush(Color.FromRgb(0x32, 0xAD, 0xE6));
            }
            else
            {
                btBg.Background = new SolidColorBrush(Color.FromRgb(0x8E, 0x8E, 0x93));
            }
        }
    }

    private string GetWifiSsid()
    {
        try
        {
            var profile = NetworkInformation.GetInternetConnectionProfile();
            if (profile != null && profile.IsWlanConnectionProfile)
                return profile.WlanConnectionProfileDetails.GetConnectedSsid();
        }
        catch { }
        return "";
    }

    private void Wifi_Click(object sender, RoutedEventArgs e) => ToggleRadio(_wifiRadio, WifiBtn);
    private void Bluetooth_Click(object sender, RoutedEventArgs e) => ToggleRadio(_bluetoothRadio, BtBtn);

    private async void ToggleRadio(Radio? radio, Button btn)
    {
        if (radio != null)
        {
            await radio.SetStateAsync(radio.State == RadioState.On ? RadioState.Off : RadioState.On);
            UpdateRadioUI();
        }
        else 
        {
            // Visual toggle if radio not found
            if (btn.Background is SolidColorBrush brush)
            {
                 // Simple toggle grey/color logic
                 bool isColor = brush.Color.R != 0x8E;
                 btn.Background = isColor ? new SolidColorBrush(Color.FromRgb(0x8E, 0x8E, 0x93)) : new SolidColorBrush(Color.FromRgb(0x00, 0x7A, 0xFF));
            }
        }
    }

    private void Settings_Click(object sender, RoutedEventArgs e) { } // Removed from UI
    private void Lock_Click(object sender, RoutedEventArgs e) { } // Removed from UI

    // Context Menu
    private void Lock_Checked(object sender, RoutedEventArgs e) => _isLocked = true;
    private void Lock_Unchecked(object sender, RoutedEventArgs e) => _isLocked = false;
    private void Theme_Checked(object sender, RoutedEventArgs e) { if(MainBorder!=null) MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F01C1C1E")); }
    private void Theme_Unchecked(object sender, RoutedEventArgs e) { if(MainBorder!=null) MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F2F2F7")); }
    
    private void SetSize_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item && double.TryParse(item.Tag.ToString(), out double size))
        {
            // Add 40 (20+20) for Margin
            this.Width = size + 40;
            this.Height = size + 40;
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e) 
    {
        SaveConfig();
        Close();
    }
    
    private string _configPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinWidgets", "control.json");

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        SaveConfig();
    }

    private void Startup_Click(object sender, RoutedEventArgs e) => SetStartup(StartupItem.IsChecked);
    
    private void SetStartup(bool enable)
    {
        try
        {
            string keyName = "ControlWidget";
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

    private void SaveConfig()
    {
        try
        {
            var data = new { Top = this.Top, Left = this.Left, Locked = _isLocked };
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
                StartupItem.IsChecked = key.GetValue("ControlWidget") != null;

            if (System.IO.File.Exists(_configPath))
            {
                var json = System.IO.File.ReadAllText(_configPath);
                using (var doc = System.Text.Json.JsonDocument.Parse(json))
                {
                    var root = doc.RootElement;
                    if(root.TryGetProperty("Top", out var t)) this.Top = t.GetDouble();
                    if(root.TryGetProperty("Left", out var l)) this.Left = l.GetDouble();
                    if(root.TryGetProperty("Locked", out var lo)) _isLocked = lo.GetBoolean();
                }
                 // Update Checkbox
                 foreach(MenuItem item in ((ContextMenu)MainBorder.ContextMenu).Items)
                    if(item.Header.ToString() == "Lock Position") item.IsChecked = _isLocked;
            }
        }
        catch { }
        
        AnimateEntrance();
    }

    private void AnimateEntrance()
    {
        // Animation disabled - Windows don't support RenderTransform
        // Just ensure the window is visible
        this.Opacity = 1;
    }

    // Taskbar Hiding
    private void HideFromTaskbar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TOOLWINDOW);
    }
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
}
