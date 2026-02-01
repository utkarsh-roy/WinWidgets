using System;
using System.Windows.Controls;

namespace WinWidgets.Views
{
    public partial class ClockVertical : UserControl
    {
        public ClockVertical()
        {
            InitializeComponent();
        }

        public void UpdateTime(DateTime time)
        {
            HourText.Text = time.ToString("HH");
            MinuteText.Text = time.ToString("mm");
            DateText.Text = time.ToString("dd, MMM").ToUpper();
        }
    }
}
