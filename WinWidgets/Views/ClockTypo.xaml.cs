using System;
using System.Windows.Controls;

namespace WinWidgets.Views;

public partial class ClockTypo : UserControl
{
    public ClockTypo()
    {
        InitializeComponent();
    }

    public void UpdateTime(DateTime time)
    {
        // Large digital display
        HourText.Text = time.ToString("HH");
        MinuteText.Text = time.ToString("mm");
        
        // Date display
        DayText.Text = time.ToString("dddd");
        DateText.Text = time.ToString("MMM d");
    }
}
