using System;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Text.Json;

namespace WinWidgets;

public partial class CalendarWindow : Window
{
    private DateTime _currentMonth;
    private bool _isDarkMode = false;
    private int? _selectedDay = null;
    private Border? _selectedCell = null;

    public CalendarWindow()
    {
        InitializeComponent();
        
        _currentMonth = DateTime.Today;
        RenderCalendar();

        LoadConfigAndStartup();

        Application.Current.SessionEnding += (s, e) => SaveConfig();
        this.Closed += (s, e) => SaveConfig();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TOOLWINDOW);
    }

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    private void RenderCalendar()
    {
        _selectedDay = null;
        _selectedCell = null;
        
        MonthYearText.Text = _currentMonth.ToString("MMMM yyyy");
        DateGrid.Children.Clear();

        DateTime firstDay = new DateTime(_currentMonth.Year, _currentMonth.Month, 1);
        int daysInMonth = DateTime.DaysInMonth(_currentMonth.Year, _currentMonth.Month);
        
        // Monday = 0, Sunday = 6
        int startOffset = (int)firstDay.DayOfWeek - 1; 
        if (startOffset < 0) startOffset = 6;

        // Previous month days
        DateTime prevMonth = _currentMonth.AddMonths(-1);
        int prevMonthDays = DateTime.DaysInMonth(prevMonth.Year, prevMonth.Month);
        for (int i = 0; i < startOffset; i++)
        {
            int day = prevMonthDays - startOffset + 1 + i;
            DateGrid.Children.Add(CreateDayCell(day, false, false));
        }

        // Current month days
        DateTime today = DateTime.Today;
        for (int day = 1; day <= daysInMonth; day++)
        {
            DateTime date = new DateTime(_currentMonth.Year, _currentMonth.Month, day);
            bool isToday = date == today;
            DateGrid.Children.Add(CreateDayCell(day, true, isToday));
        }

        // Next month days to fill 42 cells (6 rows)
        int totalCells = startOffset + daysInMonth;
        int remaining = 42 - totalCells;
        for (int i = 1; i <= remaining; i++)
        {
            DateGrid.Children.Add(CreateDayCell(i, false, false));
        }
    }

    private Border CreateDayCell(int dayNum, bool isCurrentMonth, bool isToday)
    {
        // Outer container - fills entire grid cell
        Border cell = new Border
        {
            Background = Brushes.Transparent,
            Cursor = isCurrentMonth ? Cursors.Hand : Cursors.Arrow
        };

        // Inner rounded box for highlight
        Border inner = new Border
        {
            CornerRadius = new CornerRadius(6),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Width = 28,
            Height = 28
        };

        if (isToday)
        {
            inner.Background = new SolidColorBrush(Color.FromRgb(0x35, 0x7A, 0xE8));
        }

        // Text
        Brush textColor;
        if (isToday)
        {
            textColor = Brushes.White;
        }
        else if (!isCurrentMonth)
        {
            textColor = _isDarkMode 
                ? new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)) 
                : new SolidColorBrush(Color.FromRgb(0xBB, 0xBB, 0xBB));
        }
        else
        {
            textColor = _isDarkMode ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A));
        }

        TextBlock text = new TextBlock
        {
            Text = dayNum.ToString(),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = textColor,
            FontSize = 14,
            FontWeight = FontWeights.Normal
        };

        inner.Child = text;
        cell.Child = inner;

        // Interaction for current month only
        if (isCurrentMonth && !isToday)
        {
            cell.MouseEnter += (s, e) =>
            {
                if (_selectedDay != dayNum)
                    inner.Background = _isDarkMode 
                        ? new SolidColorBrush(Color.FromRgb(0x45, 0x45, 0x48)) 
                        : new SolidColorBrush(Color.FromRgb(0xE5, 0xE5, 0xE8));
            };
            
            cell.MouseLeave += (s, e) =>
            {
                if (_selectedDay != dayNum)
                    inner.Background = Brushes.Transparent;
            };
            
            cell.MouseLeftButtonDown += (s, e) =>
            {
                SelectDate(dayNum, inner, text);
                e.Handled = true;
            };
        }

        return cell;
    }

    private void SelectDate(int day, Border inner, TextBlock text)
    {
        // Clear previous
        if (_selectedCell != null)
        {
            _selectedCell.Background = Brushes.Transparent;
            if (_selectedCell.Child is TextBlock prevText)
            {
                prevText.Foreground = _isDarkMode ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A));
            }
        }

        _selectedDay = day;
        _selectedCell = inner;

        inner.Background = new SolidColorBrush(Color.FromRgb(0x35, 0x7A, 0xE8));
        text.Foreground = Brushes.White;
    }

    private async void PrevMonth_Click(object sender, MouseButtonEventArgs e)
    {
        await AnimateGrid(-12);
        _currentMonth = _currentMonth.AddMonths(-1);
        RenderCalendar();
        await AnimateGrid(0, 12);
    }

    private async void NextMonth_Click(object sender, MouseButtonEventArgs e)
    {
        await AnimateGrid(12);
        _currentMonth = _currentMonth.AddMonths(1);
        RenderCalendar();
        await AnimateGrid(0, -12);
    }

    private System.Threading.Tasks.Task AnimateGrid(double toX, double fromX = 0)
    {
        var tcs = new System.Threading.Tasks.TaskCompletionSource<bool>();
        
        var anim = new DoubleAnimation
        {
            From = fromX == 0 ? GridTransform.X : fromX,
            To = toX,
            Duration = TimeSpan.FromMilliseconds(100),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        anim.Completed += (s, e) => tcs.SetResult(true);

        var fade = new DoubleAnimation
        {
            To = toX == 0 ? 1 : 0.5,
            Duration = TimeSpan.FromMilliseconds(100)
        };
        
        GridTransform.BeginAnimation(TranslateTransform.XProperty, anim);
        DateGrid.BeginAnimation(UIElement.OpacityProperty, fade);

        return tcs.Task;
    }

    private void SetSize_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item && double.TryParse(item.Tag.ToString(), out double size))
        {
            this.Width = size;
            this.Height = size;
        }
    }

    private void DarkMode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem)
        {
            _isDarkMode = menuItem.IsChecked;
            ApplyTheme();
        }
    }

    private void ApplyTheme()
    {
        if (_isDarkMode)
        {
            // Matte Black - same as clock widget
            MainBorder.Background = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1E));
            MonthYearText.Foreground = Brushes.White;
            PrevBtn.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
            NextBtn.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
            
            foreach (TextBlock tb in WeekHeaders.Children)
                tb.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
        }
        else
        {
            MainBorder.Background = Brushes.White;
            MonthYearText.Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A));
            PrevBtn.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
            NextBtn.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
            
            foreach (TextBlock tb in WeekHeaders.Children)
                tb.Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
        }

        RenderCalendar();
    }

    private void Exit_Click(object sender, RoutedEventArgs e) 
    {
        SaveConfig();
        Close();
    }

    private string _configPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinWidgets", "calendar.json");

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
            string keyName = "CalendarWidget";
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
            var data = new { Top = this.Top, Left = this.Left, Locked = _isLocked, Dark = _isDarkMode };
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
                StartupItem.IsChecked = key.GetValue("CalendarWidget") != null;

            if (System.IO.File.Exists(_configPath))
            {
                var json = System.IO.File.ReadAllText(_configPath);
                using (var doc = System.Text.Json.JsonDocument.Parse(json))
                {
                    var root = doc.RootElement;
                    if(root.TryGetProperty("Top", out var t)) this.Top = t.GetDouble();
                    if(root.TryGetProperty("Left", out var l)) this.Left = l.GetDouble();
                    if(root.TryGetProperty("Locked", out var lo)) _isLocked = lo.GetBoolean();
                    if(root.TryGetProperty("Dark", out var d)) 
                    {
                        _isDarkMode = d.GetBoolean();
                        DarkItem.IsChecked = _isDarkMode;
                        ApplyTheme();
                    }
                }
                
                // Update Lock Checkbox
                 foreach(MenuItem item in ((ContextMenu)MainBorder.ContextMenu).Items)
                    if(item.Header.ToString() == "Lock Position") item.IsChecked = _isLocked;
            }
        }
        catch { }
        
        AnimateEntrance();
    }

    private void AnimateEntrance()
    {
        this.Opacity = 1;
    }

    private bool _isLocked = false;
    private void Lock_Checked(object sender, RoutedEventArgs e) => _isLocked = true;
    private void Lock_Unchecked(object sender, RoutedEventArgs e) => _isLocked = false;

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (!_isLocked) this.DragMove();
    }
}
