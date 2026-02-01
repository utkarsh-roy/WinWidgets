using System;
using System.Management;
using System.Windows.Controls;
using System.Windows.Media;

namespace WinWidgets.Views;

public partial class ClockModular : UserControl
{
    private bool _isDarkMode = true;
    
    public ClockModular()
    {
        InitializeComponent();
    }

    public void UpdateTime(DateTime time)
    {
        HourText.Text = time.ToString("HH");
        MinuteText.Text = time.ToString("mm");
        SecondText.Text = time.ToString("ss");
        
        DayText.Text = time.ToString("ddd").ToUpper();
        DateText.Text = time.ToString("dd");
        
        // Update seconds progress bar (0-60 mapped to 0-220 width)
        double progressWidth = (time.Second / 60.0) * 220;
        SecondsProgress.Width = progressWidth;
        
        // Update battery and CPU temp every 5 seconds
        if (time.Second % 5 == 0)
        {
            UpdateBattery();
            UpdateCpuTemp();
        }
    }
    
    public void SetDarkMode(bool isDark)
    {
        _isDarkMode = isDark;
        ApplyTheme();
    }
    
    private void ApplyTheme()
    {
        if (_isDarkMode)
        {
            // Matte Black theme
            BgGradient1.Color = Color.FromRgb(0x1A, 0x1A, 0x1E);
            BgGradient2.Color = Color.FromRgb(0x0D, 0x0D, 0x0F);
            BorderGradient1.Color = Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF);
            BorderGradient2.Color = Color.FromArgb(0x08, 0xFF, 0xFF, 0xFF);
            
            // Text colors - light on dark
            HourText.Foreground = new SolidColorBrush(Colors.White);
            MinuteText.Foreground = new SolidColorBrush(Colors.White);
            ColonText.Foreground = new SolidColorBrush(Color.FromRgb(0x48, 0x48, 0x4A));
            DateText.Foreground = new SolidColorBrush(Colors.White);
            DayText.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
            SecondText.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xE6, 0x6D)); // Yellow
            SecLabel.Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66));
            BatteryLabel.Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66));
            
            // Backgrounds
            ProgressBg.Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x2E));
            BatteryBg.Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x2E));
            TempBadge.Background = new SolidColorBrush(Color.FromArgb(0x15, 0xFF, 0xFF, 0xFF));
            SecondsBadge.Background = new SolidColorBrush(Color.FromArgb(0x10, 0xFF, 0xFF, 0xFF));
            
            TimeGlow.Opacity = 0.1;
        }
        else
        {
            // Pure White theme
            BgGradient1.Color = Color.FromRgb(0xFF, 0xFF, 0xFF);
            BgGradient2.Color = Color.FromRgb(0xF5, 0xF5, 0xF7);
            BorderGradient1.Color = Color.FromArgb(0x15, 0x00, 0x00, 0x00);
            BorderGradient2.Color = Color.FromArgb(0x08, 0x00, 0x00, 0x00);
            
            // Text colors - dark on light
            HourText.Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1E));
            MinuteText.Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1E));
            ColonText.Foreground = new SolidColorBrush(Color.FromRgb(0xC0, 0xC0, 0xC0));
            DateText.Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1E));
            DayText.Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66));
            SecondText.Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0x9F, 0x00)); // Darker Yellow
            SecLabel.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
            BatteryLabel.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
            
            // Backgrounds
            ProgressBg.Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xEA));
            BatteryBg.Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xEA));
            TempBadge.Background = new SolidColorBrush(Color.FromArgb(0x10, 0x00, 0x00, 0x00));
            SecondsBadge.Background = new SolidColorBrush(Color.FromArgb(0x08, 0x00, 0x00, 0x00));
            
            TimeGlow.Opacity = 0.05;
        }
    }
    
    private void UpdateCpuTemp()
    {
        try
        {
            double? temp = GetCpuTemperature();
            if (temp.HasValue)
            {
                TempText.Text = $"{temp.Value:F0}°C";
                
                // Color based on temp
                if (temp.Value >= 80)
                    TempText.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x55, 0x55)); // Red - Hot
                else if (temp.Value >= 60)
                    TempText.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x9F, 0x00)); // Orange - Warm
                else
                    TempText.Foreground = new SolidColorBrush(Color.FromRgb(0x4E, 0xCD, 0xC4)); // Teal - Cool
            }
            else
            {
                TempText.Text = "N/A";
                TempText.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
            }
        }
        catch
        {
            TempText.Text = "N/A";
        }
    }
    
    private double? GetCpuTemperature()
    {
        try
        {
            // Try MSAcpi_ThermalZoneTemperature (works on most laptops)
            using var searcher = new ManagementObjectSearcher(@"root\WMI", 
                "SELECT * FROM MSAcpi_ThermalZoneTemperature");
            
            foreach (ManagementObject obj in searcher.Get())
            {
                var temp = obj["CurrentTemperature"];
                if (temp != null)
                {
                    // Convert from tenths of Kelvin to Celsius
                    double kelvin = Convert.ToDouble(temp) / 10.0;
                    return kelvin - 273.15;
                }
            }
        }
        catch { }
        
        return null;
    }
    
    private void UpdateBattery()
    {
        try
        {
            int batteryPercent = GetBatteryPercentage();
            
            if (batteryPercent >= 0)
            {
                BatteryText.Text = $"{batteryPercent}%";
                double fillWidth = (batteryPercent / 100.0) * 78;
                BatteryFill.Width = fillWidth;
                
                // Color based on level
                if (batteryPercent <= 20)
                    BatteryText.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x55, 0x55));
                else if (batteryPercent <= 50)
                    BatteryText.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xB8, 0x00));
                else
                    BatteryText.Foreground = new SolidColorBrush(Color.FromRgb(0x34, 0xC7, 0x59));
            }
            else
            {
                BatteryText.Text = "AC";
                BatteryFill.Width = 78;
                BatteryText.Foreground = new SolidColorBrush(Color.FromRgb(0x34, 0xC7, 0x59));
            }
        }
        catch
        {
            BatteryText.Text = "N/A";
            BatteryFill.Width = 0;
        }
    }
    
    private int GetBatteryPercentage()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Battery");
            foreach (ManagementObject obj in searcher.Get())
            {
                var percent = obj["EstimatedChargeRemaining"];
                if (percent != null)
                    return Convert.ToInt32(percent);
            }
        }
        catch { }
        return -1;
    }
}
