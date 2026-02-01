using System;
using System.Windows.Controls;
using System.Windows.Media;

namespace WinWidgets.Views;

public partial class ClockChronograph : UserControl
{
    public ClockChronograph()
    {
        InitializeComponent();
    }

    public void UpdateTime(DateTime time)
    {
        // Analog Hands
        ((RotateTransform)SecondHand.RenderTransform).Angle = time.Second * 6;
        ((RotateTransform)MinuteHand.RenderTransform).Angle = (time.Minute * 6) + (time.Second * 0.1);
        ((RotateTransform)HourHand.RenderTransform).Angle = (time.Hour * 30) + (time.Minute * 0.5);

        // Sub-Dials
        
        // Day of Week (0-6 mapped to 0-360? Or simplified sectors)
        // Let's assume circle represents Mon-Sun (7 days). 360 / 7 = ~51.4 deg
        // Sunday=0, Monday=1...
        int dayIndex = (int)time.DayOfWeek; 
        ((RotateTransform)DayHand.RenderTransform).Angle = dayIndex * (360.0 / 7.0);

        // Date Text
        DateText.Text = time.Day.ToString();

        // 24-Hour Hand
        double hour24 = time.Hour + (time.Minute / 60.0);
        ((RotateTransform)Hour24Hand.RenderTransform).Angle = hour24 * 15; // 360 / 24 = 15 deg per hour
    }
}
