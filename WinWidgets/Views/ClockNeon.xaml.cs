using System;
using System.Windows.Controls;

namespace WinWidgets.Views;

public partial class ClockNeon : UserControl
{
    public ClockNeon()
    {
        InitializeComponent();
    }

    public void UpdateTime(DateTime time)
    {
        MainTimeText.Text = time.ToString("HH:mm");
        DateText.Text = time.ToString("MMM-dd").ToUpper();
    }
}
