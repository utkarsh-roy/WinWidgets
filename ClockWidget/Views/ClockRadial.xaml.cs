using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WinWidgets.Views;

public partial class ClockRadial : UserControl
{
    public ClockRadial()
    {
        InitializeComponent();
    }

    public void UpdateTime(DateTime time)
    {
        TimeText.Text = time.ToString("hh:mm");
        AmPmText.Text = time.ToString("tt");

        // Calculate progress 0.0 to 1.0
        double secondProg = time.Second / 60.0;
        double minuteProg = (time.Minute + secondProg) / 60.0;
        double hourProg = ((time.Hour % 12) + minuteProg) / 12.0;
        
        // Center is 150,150 (since size is 300x300, usually)
        // But we rely on ActualWidth/Height if dynamic customization. 
        // For fixed widget assume 300x300 for calculation logic
        Point center = new Point(150, 150);

        // Update Paths (Radius matches the Ellipses in XAML: 260->130, 200->100, 140->70)
        HourArc.Data = CreateArcGeometry(center, 130, 0, hourProg * 360);
        MinuteArc.Data = CreateArcGeometry(center, 100, 0, minuteProg * 360);
        SecondArc.Data = CreateArcGeometry(center, 70, 0, secondProg * 360);
    }

    private Geometry CreateArcGeometry(Point center, double radius, double startAngle, double sweepAngle)
    {
        // Adjust coordinate system: 0 degrees is usually East (Right). Clock starts North (Top, -90 deg).
        // Let's offset by -90 so 0 input = Top.
        double startRad = (startAngle - 90) * Math.PI / 180;
        double endRad = (startAngle + sweepAngle - 90) * Math.PI / 180;

        // If circle (360), make it 359.99 to avoid disappearance logic of single point
        if (sweepAngle >= 360) sweepAngle = 359.99;

        Point startPoint = new Point(
            center.X + radius * Math.Cos(startRad),
            center.Y + radius * Math.Sin(startRad));

        Point endPoint = new Point(
            center.X + radius * Math.Cos(endRad),
            center.Y + radius * Math.Sin(endRad));

        bool largeArc = sweepAngle > 180.0;

        PathGeometry geo = new PathGeometry();
        PathFigure fig = new PathFigure();
        fig.StartPoint = startPoint;
        fig.IsClosed = false;
        
        ArcSegment arc = new ArcSegment();
        arc.Point = endPoint;
        arc.Size = new Size(radius, radius);
        arc.SweepDirection = SweepDirection.Clockwise;
        arc.IsLargeArc = largeArc;
        
        fig.Segments.Add(arc);
        geo.Figures.Add(fig);
        
        return geo;
    }
}
