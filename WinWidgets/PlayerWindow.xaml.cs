using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace WinWidgets;

public partial class PlayerWindow : Window
{
    private GlobalSystemMediaTransportControlsSessionManager _sessionManager;
    private GlobalSystemMediaTransportControlsSession _currentSession;

    private DispatcherTimer _progressTimer;

    public PlayerWindow()
    {
        InitializeComponent();
        
        // Apply Initial Style (Clip Logic)
        ApplyStyle("Wide");

        _progressTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _progressTimer.Tick += ProgressTimer_Tick;
        InitializeMediaSession();
    }

    private async void InitializeMediaSession()
    {
        try
        {
            _sessionManager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _sessionManager.CurrentSessionChanged += SessionManager_CurrentSessionChanged;
            
            // Initial Check
            UpdateSession(_sessionManager.GetCurrentSession());
        }
        catch
        {
            // Fallback or Error handling
            TitleText.Text = "System Integration Failed";
        }
    }

    private void SessionManager_CurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args)
    {
        UpdateSession(sender.GetCurrentSession());
    }

    private void UpdateSession(GlobalSystemMediaTransportControlsSession session)
    {
        if (_currentSession != null)
        {
            _currentSession.MediaPropertiesChanged -= CurrentSession_MediaPropertiesChanged;
            _currentSession.PlaybackInfoChanged -= CurrentSession_PlaybackInfoChanged;
        }

        _currentSession = session;

        if (_currentSession != null)
        {
            _currentSession.MediaPropertiesChanged += CurrentSession_MediaPropertiesChanged;
            _currentSession.PlaybackInfoChanged += CurrentSession_PlaybackInfoChanged;
            
            Dispatcher.Invoke(() => UpdateMediaInfo());
            Dispatcher.Invoke(() => UpdatePlaybackInfo());
        }
        else
        {
            Dispatcher.Invoke(() => 
            {
                TitleText.Text = "No Media Playing";
                ArtistText.Text = "System Audio";
                // Reset Art
                BackgroundArt.ImageSource = new BitmapImage(new Uri("https://upload.wikimedia.org/wikipedia/commons/thumb/c/c1/Doll_face_silver_Persian.jpg/640px-Doll_face_silver_Persian.jpg")); 
            });
        }
    }

    private void CurrentSession_PlaybackInfoChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args) => Dispatcher.Invoke(() => UpdatePlaybackInfo());
    private void CurrentSession_MediaPropertiesChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args) => Dispatcher.Invoke(() => UpdateMediaInfo());

    private async void UpdateMediaInfo()
    {
        if (_currentSession == null) return;

        try
        {
            var props = await _currentSession.TryGetMediaPropertiesAsync();
            if (props == null) return;

            TitleText.Text = string.IsNullOrEmpty(props.Title) ? "Unknown Title" : props.Title;
            ArtistText.Text = string.IsNullOrEmpty(props.Artist) ? "Unknown Artist" : props.Artist;

            if (props.Thumbnail != null)
            {
                using var stream = await props.Thumbnail.OpenReadAsync();
                if (stream != null)
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.StreamSource = stream.AsStream();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit(); // Important to freeze/endinit
                    
                    BackgroundArt.ImageSource = bitmap;
                }
            }
            else
            {
                ResetToDefaultTheme();
            }
        }
        catch { ResetToDefaultTheme(); }
    }
    
    // update: Removed unused UpdateBackgroundColor logic for simplicity in this iteration

    private void UpdatePlaybackInfo()
    {
        if (_currentSession == null) return;

        var info = _currentSession.GetPlaybackInfo();
        if (info == null) return;

        bool isPlaying = info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        
        // Update PlayPause Button Icon (Using path data or content change?)
        // The XAML uses a Path inside the button. We can just toggle visibility or geometry if we had named paths.
        // For now, let's just assume the button Click handles the action, and we don't drastically change the icon 
        // OR we can swap the geometry resource if we want to be fancy.
        // Simpler: Just opacity or color shift for now to indicate state? 
        // Actually, let's reuse the Geometry logic from XAML resources if accessible, or just leave as toggle.
        
        // Proper way:
        if (PlayPauseIcon != null)
        {
             PlayPauseIcon.Data = isPlaying ? (Geometry)FindResource("PauseGeometry") : (Geometry)FindResource("PlayGeometry");
        }
        
        if (isPlaying) _progressTimer.Start();
        else _progressTimer.Stop();
    }
    
    private void ProgressTimer_Tick(object sender, EventArgs e)
    {
        if (_currentSession == null) return;
        var timeline = _currentSession.GetTimelineProperties();
        if (timeline == null) return;
        
        ProgressBar.Minimum = timeline.StartTime.TotalSeconds;
        ProgressBar.Maximum = timeline.EndTime.TotalSeconds;
        
        // Use LastUpdatedTime to extrapolate current position for smoothness if supported
        // Otherwise fallback to Position snapshot
        var position = timeline.Position;
        if (timeline.LastUpdatedTime != default(DateTimeOffset))
        {
             position += (DateTimeOffset.Now - timeline.LastUpdatedTime);
        }
        
        // Clamp value
        double val = position.TotalSeconds;
        if (val > ProgressBar.Maximum) val = ProgressBar.Maximum;
        if (val < ProgressBar.Minimum) val = ProgressBar.Minimum;
        
        ProgressBar.Value = val;
    }

    private async void PlayPause_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSession != null)
        {
             await _currentSession.TryTogglePlayPauseAsync();
        }
    }

    private async void Prev_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSession != null)
        {
            await _currentSession.TrySkipPreviousAsync();
        }
    }

    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        if (_currentSession != null)
        {
            await _currentSession.TrySkipNextAsync();
        }
    }

    private void SetStyle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item)
        {
            ApplyStyle(item.Tag.ToString());
        }
    }

    private void SetScale_Click(object sender, RoutedEventArgs e)
    {
         if (sender is MenuItem item && double.TryParse(item.Tag.ToString(), out double scale))
         {
             // Simple scale implementation - Assuming Wide base
             // For a robust implementation, store current base size (Style) and multiply
             // For now, just scaling Width/Height proportionally from current
             // Actually, let's keep it simple: Style resets Scale. Scale multiplies current.
             this.Width *= scale;
             this.Height *= scale;
         }
    }

    private void ApplyStyle(string style)
    {
        // Reset Base Layout
        Grid.SetColumn(ControlsPanel, 1);
        Grid.SetColumnSpan(ControlsPanel, 1);
        ControlsPanel.HorizontalAlignment = HorizontalAlignment.Right;
        TextPanel.Visibility = Visibility.Visible;
        ProgressBar.Visibility = Visibility.Visible;
        
        // Default Wide - iOS Style Radius (26%)
        double w = 380;
        double h = 160;
        double radius = 42; // Very Rounded Capsule

        switch (style)
        {
            case "Square":
                w = 250; h = 250;
                radius = 60; // Hyper-Rounded Square (24%)
                // Compact: Center Controls, Hide Text
                Grid.SetColumn(ControlsPanel, 0);
                Grid.SetColumnSpan(ControlsPanel, 2);
                ControlsPanel.HorizontalAlignment = HorizontalAlignment.Center;
                TextPanel.Visibility = Visibility.Collapsed;
                break;

            case "Circle":
                w = 220; h = 220; radius = 110;
                // Minimal: Center Controls, Hide Text, Hide Progress
                Grid.SetColumn(ControlsPanel, 0);
                Grid.SetColumnSpan(ControlsPanel, 2);
                ControlsPanel.HorizontalAlignment = HorizontalAlignment.Center;
                TextPanel.Visibility = Visibility.Collapsed;
                ProgressBar.Visibility = Visibility.Collapsed;
                break;
                
            case "Wide":
            default:
                // Already reset
                break;
        }

        this.Width = w;
        this.Height = h;
        MainBorder.CornerRadius = new CornerRadius(radius);
        
        // Remove Clip from MainBorder (to let shadow show)
        MainBorder.Clip = null;

        // Remove Clip from MainBorder (to let shadow show)
        MainBorder.Clip = null;

        // Clip the Inner Content Grid strictly to the shape
        // Adjust for MainBorder Margin (10 on each side = 20 total)
        // contentW = w - 20, contentH = h - 20
        double contentW = w - 20;
        double contentH = h - 20;

        var clipGeom = new System.Windows.Media.RectangleGeometry 
        { 
            Rect = new System.Windows.Rect(0, 0, contentW, contentH), 
            RadiusX = radius, 
            RadiusY = radius 
        };
        
        if (ContentRoot != null)
        {
             ContentRoot.Clip = clipGeom;
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        this.DragMove();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TOOLWINDOW);
    }

    private void ResetToDefaultTheme()
    {
        BackgroundArt.ImageSource = new BitmapImage(new Uri("https://upload.wikimedia.org/wikipedia/commons/thumb/c/c1/Doll_face_silver_Persian.jpg/640px-Doll_face_silver_Persian.jpg")); 
    }

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
}
