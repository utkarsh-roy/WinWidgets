using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WinWidgets.Views;

public partial class ClockSolar : UserControl
{
    public ClockSolar()
    {
        InitializeComponent();
    }

    public void UpdateTime(DateTime time)
    {
        TimeText.Text = time.ToString("HH:mm");

        double totalMinutes = (time.Hour * 60) + time.Minute;
        
        // Define Day Cycle
        double sunrise = 6 * 60;       // 06:00
        double goldenHourStart = 17 * 60; // 17:00
        double sunset = 19 * 60;       // 19:00
        
        // Determine Phase
        string phase;
        string desc;
        bool isSun;
        Color topColor, bottomColor;
        
        if (totalMinutes >= sunrise && totalMinutes < goldenHourStart)
        {
            // Day
            phase = "Day";
            desc = "Mostly clear";
            isSun = true;
            topColor = Color.FromRgb((byte)100, (byte)180, (byte)255); // Light Blue
            bottomColor = Color.FromRgb((byte)160, (byte)220, (byte)255); // Lighter Blue
        }
        else if (totalMinutes >= goldenHourStart && totalMinutes < sunset)
        {
            // Evening / Golden Hour
            phase = "Evening";
            desc = "Golden hour";
            isSun = true;
            topColor = Color.FromRgb((byte)180, (byte)140, (byte)180); // Purple-ish
            bottomColor = Color.FromRgb((byte)255, (byte)180, (byte)100); // Orange
        }
        else
        {
            // Night
            phase = "Night";
            desc = "Full moon";
            isSun = false;
            topColor = Color.FromRgb((byte)10, (byte)10, (byte)15); // Near Black
            bottomColor = Color.FromRgb((byte)20, (byte)20, (byte)30); // Dark Grey
        }
        
        PhaseText.Text = phase;
        DescriptionText.Text = desc;
        
        SkyTop.Color = topColor;
        SkyBottom.Color = bottomColor;
        
        SunVisual.Visibility = isSun ? Visibility.Visible : Visibility.Collapsed;
        MoonVisual.Visibility = isSun ? Visibility.Collapsed : Visibility.Visible;
        
        // Position on Arc
        // The arc is an ellipse: Center at (150, 225), RadiusX=175, RadiusY=125
        // We want the body to trace the top half of this ellipse based on time.
        // Sunrise (6:00) = Left edge, Noon (12:00) = Top center, Sunset (18:00) = Right edge
        
        double dayStart = sunrise;
        double dayEnd = sunset;
        double dayProgress;
        
        if (isSun)
        {
            dayProgress = (totalMinutes - dayStart) / (dayEnd - dayStart); // 0 to 1
            dayProgress = Math.Clamp(dayProgress, 0, 1);
        }
        else
        {
            // Night: Moon traces from sunset (0) to sunrise next day (1)
            double nightLength = (24 * 60) - sunset + sunrise; // Total night minutes
            double nightElapsed = (totalMinutes >= sunset) ? (totalMinutes - sunset) : (totalMinutes + (24 * 60 - sunset));
            dayProgress = nightElapsed / nightLength;
            dayProgress = Math.Clamp(dayProgress, 0, 1);
        }
        
        // Angle on ellipse: 0 = Left (180 deg), 0.5 = Top (90 deg), 1 = Right (0 deg)
        // Angle in radians: PI -> PI/2 -> 0
        double angle = Math.PI * (1 - dayProgress);
        
        // Ellipse parameters (matching XAML: Width=350, Height=250, Left=-25, Top=100)
        // Center X = -25 + 350/2 = 150
        // Center Y = 100 + 250/2 = 225
        double cx = 150;
        double cy = 225;
        double rx = 175;
        double ry = 125;
        
        double sunX = cx + rx * Math.Cos(angle) - 10; // -10 to center the 20px body
        double sunY = cy - ry * Math.Sin(angle) - 10;
        
        Canvas.SetLeft(CelestialBody, sunX);
        Canvas.SetTop(CelestialBody, sunY);
    }
}
