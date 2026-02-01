using System;
using System.Windows.Controls;
using System.Windows.Media;

namespace WinWidgets.Views
{
    public partial class ClockRoman : UserControl
    {
        public ClockRoman()
        {
            InitializeComponent();
        }

        public void UpdateTime(DateTime time)
        {
            ((RotateTransform)HourHand.RenderTransform).Angle = (time.Hour % 12 + time.Minute / 60.0) * 30;
            ((RotateTransform)MinuteHand.RenderTransform).Angle = (time.Minute + time.Second / 60.0) * 6;
            ((RotateTransform)SecondHand.RenderTransform).Angle = time.Second * 6;
        }
    }
}
