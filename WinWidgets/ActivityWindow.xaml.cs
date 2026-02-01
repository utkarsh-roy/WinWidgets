using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace WinWidgets;

public partial class ActivityWindow : Window
{
    private bool _isLocked = false;
    private DispatcherTimer _usageTimer;
    private TimeSpan _usageTime = TimeSpan.Zero;
    private bool _isSystemLocked = false;

    // Focus Timer
    private DispatcherTimer _focusTimer;
    private DateTime _focusStartTime;
    private bool _isFocusing = false;

    public ActivityWindow()
    {
        InitializeComponent();
        
        // Window Drag
        this.MouseLeftButtonDown += (s, e) => { if (!_isLocked) this.DragMove(); };

        // Date
        DateText.Text = DateTime.Now.ToString("MMM d");

        // Usage Timer
        _usageTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _usageTimer.Tick += UsageTimer_Tick;
        _usageTimer.Start();

        // Focus Timer
        _focusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _focusTimer.Tick += FocusTimer_Tick;

        // System Events
        SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;

        // Init Arc
        UpdateArc(0);

        // Remove from Taskbar
        Loaded += (s, e) => HideFromTaskbar();
    }

    private void HideFromTaskbar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TOOLWINDOW);
    }
    
    // P/Invoke
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock) _isSystemLocked = true;
        else if (e.Reason == SessionSwitchReason.SessionUnlock) _isSystemLocked = false;
    }

    private void UsageTimer_Tick(object? sender, EventArgs e)
    {
        if (!_isSystemLocked)
        {
            _usageTime = _usageTime.Add(TimeSpan.FromMinutes(1));
            ScreenTimeLarge.Text = $"{_usageTime.Hours}h {_usageTime.Minutes}m";
            
            // Update Arc (Example: Target 10 Hours = 600 mins)
            double targetMins = 600; 
            double current = _usageTime.TotalMinutes;
            double percentage = Math.Min(current / targetMins, 1.0);
            UpdateArc(percentage);
        }
    }

    // Draw Arc Math
    private void UpdateArc(double percentage)
    {
        // 0 to 1
        if (percentage <= 0.001) percentage = 0.001; // Avoid 0 artifacts
        
        double angle = percentage * 360;
        double radius = 80;
        double cx = 80;
        double cy = 80;

        // Start at top (0,-r) relative to center, but Canvas coords are (cx, cy-r) = (80, 0)
        // We actually need StartPoint to be top center.
        // In XAML PathFigure StartPoint="80,0". 

        // Calculate End Point
        double angleRad = (angle - 90) * Math.PI / 180.0; // -90 to start from top
        double endX = cx + radius * Math.Cos(angleRad);
        double endY = cy + radius * Math.Sin(angleRad);

        ProgressArc.Point = new Point(endX, endY);
        ProgressArc.IsLargeArc = angle > 180;
    }

    // Focus Logic
    private void FocusToggle_Click(object sender, RoutedEventArgs e)
    {
        _isFocusing = !_isFocusing;
        if (_isFocusing)
        {
            _focusStartTime = DateTime.Now;
            _focusTimer.Start();
            FocusBtnText.Text = "Stop";
            FocusStatus.Text = "Focusing...";
            
            if (sender is Button btn) btn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF3B30")); // Red
        }
        else
        {
            _focusTimer.Stop();
            FocusBtnText.Text = "Start";
            FocusStatus.Text = "Session Ended";
             if (sender is Button btn) btn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#32D74B")); // Green
        }
    }

    private void FocusTimer_Tick(object? sender, EventArgs e)
    {
        var elapsed = DateTime.Now - _focusStartTime;
        FocusStatus.Text = $"{(int)elapsed.TotalMinutes}m {elapsed.Seconds}s";
    }

    private void Lock_Checked(object sender, RoutedEventArgs e) => _isLocked = true;
    private void Lock_Unchecked(object sender, RoutedEventArgs e) => _isLocked = false;

    private void Theme_Checked(object sender, RoutedEventArgs e) 
    {
         if (MainBorder != null) MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F01C1C1E"));
    }
    
    private void Theme_Unchecked(object sender, RoutedEventArgs e)
    {
         if (MainBorder != null) MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F2F2F7")); // Light
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
