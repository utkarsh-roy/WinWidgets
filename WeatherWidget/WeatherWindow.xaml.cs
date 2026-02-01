using System;
using Microsoft.Win32;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace WinWidgets;

public partial class WeatherWindow : Window
{
    private static readonly HttpClient client = new HttpClient();
    public enum WidgetTheme { Glyph } // Simplified
    private WidgetTheme _currentTheme = WidgetTheme.Glyph;

    private DispatcherTimer _refreshTimer;
    private bool _isNight = false;

    // Default Location: London
    private double _lat = 51.5074;
    private double _lon = -0.1278;
    private string _cityName = "London";
    private string _countryName = "";

    public WeatherWindow()
    {
        InitializeComponent();
        
        LoadConfigAndStartup();

        Application.Current.SessionEnding += (s, e) => SaveConfig();
        this.Closed += (s, e) => SaveConfig();

        _refreshTimer = new DispatcherTimer();

        _refreshTimer = new DispatcherTimer();
        _refreshTimer.Interval = TimeSpan.FromMinutes(30);
        _refreshTimer.Tick += async (s, e) => { await FetchWeather(); await FetchAQI(); };
        _refreshTimer.Start();

        Loaded += async (s, e) => 
        { 
            ApplyTheme(_currentTheme);
            await FetchWeather(); 
            await FetchAQI(); 
            AnimateEntrance(); 
        };
    }

    private void AnimateEntrance()
    {
        TranslateTransform trans = new TranslateTransform(0, 20);
        
        if (HeroLocationText != null) HeroLocationText.RenderTransform = trans;
        if (HeroTempText != null) HeroTempText.RenderTransform = trans;
        if (DetailLocationText != null) DetailLocationText.RenderTransform = trans;
        if (DetailTempText != null) DetailTempText.RenderTransform = trans;
        
        DoubleAnimation anim = new DoubleAnimation(0, TimeSpan.FromSeconds(0.8));
        anim.EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut };
        trans.BeginAnimation(TranslateTransform.YProperty, anim);
    }
    
    private void SetTheme_Click(object sender, RoutedEventArgs e) { }

    private void ApplyTheme(WidgetTheme theme)
    {
        // Enforce Glyph Theme (Cyber) Logic
        
        // 1. Layout Visibility
        if (HeroGrid != null) HeroGrid.Visibility = Visibility.Collapsed;
        if (ListGrid != null) ListGrid.Visibility = Visibility.Collapsed;
        if (DetailGrid != null) DetailGrid.Visibility = Visibility.Visible;
        if (MapBorder != null) MapBorder.Visibility = Visibility.Collapsed;

        // 2. Window Styling
        if (MainBorder != null) 
        {
            MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5050510")); 
            MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2000FFFF"));
            MainBorder.CornerRadius = new CornerRadius(18);
            MainBorder.BorderThickness = new Thickness(1);
        }

        // 3. Typography
        if (DetailLocationText != null) DetailLocationText.Foreground = Brushes.White;
        if (DetailDateText != null) DetailDateText.Foreground = Brushes.Gray;
        if (DetailTempText != null) DetailTempText.Foreground = Brushes.White;
        if (DetailAqiText != null) DetailAqiText.Foreground = Brushes.Cyan;
    }

    private async Task FetchWeather()
    {
        try
        {
            HeroLocationText.Text = _cityName;
            HeroCountryText.Text = _countryName;
            DetailLocationText.Text = _cityName;
            DetailDateText.Text = DateTime.Now.ToString("ddd, h:mm tt");

            UpdateMap(_lat, _lon);

            string url = $"https://api.open-meteo.com/v1/forecast?latitude={_lat}&longitude={_lon}&current_weather=true&daily=sunrise,sunset&timezone=auto";
            string response = await client.GetStringAsync(url);
            
            using JsonDocument doc = JsonDocument.Parse(response);
            JsonElement cur = doc.RootElement.GetProperty("current_weather");
            
            double temp = cur.GetProperty("temperature").GetDouble();
            double wind = cur.GetProperty("windspeed").GetDouble();
            int weatherCode = cur.GetProperty("weathercode").GetInt32();
            int isDay = cur.GetProperty("is_day").GetInt32();
            
            HeroTempText.Text = $"{Math.Round(temp)}°";
            DetailTempText.Text = $"{Math.Round(temp)}°";
            DetailWindText.Text = $"{Math.Round(wind)}km/h";
            
            (string icon, string cond) = GetWeatherInfo(weatherCode, isDay == 1);
            
            HeroIcon.Text = icon;
            HeroIconShadow.Text = icon;
            HeroConditionText.Text = cond; // Hidden but kept for status logic
            
            DetailIcon.Text = icon;
            DetailConditionText.Text = cond;

            if (isDay == 1) HeroIconShadow.Foreground = Brushes.Orange; 
            else HeroIconShadow.Foreground = Brushes.Cyan; 
            if (weatherCode >= 51) HeroIconShadow.Foreground = Brushes.Gray;
        }
        catch
        {
            SetStatus("Connection Error");
        }
    }
    
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point mousePos = e.GetPosition(this);
        double range = 20.0; 
        double offsetX = (mousePos.X / this.ActualWidth) - 0.5;
        double offsetY = (mousePos.Y / this.ActualHeight) - 0.5;
        MapParallax.X = -offsetX * range;
        MapParallax.Y = -offsetY * range;
        IconParallax.X = offsetX * 10;
        IconParallax.Y = offsetY * 10;
    }

    private (string, string) GetWeatherInfo(int code, bool isDay)
    {
        return code switch
        {
            0 => (isDay ? "☀️" : "🌙", "Clear Sky"),
            1 or 2 or 3 => (isDay ? "⛅" : "☁️", "Partly Cloudy"),
            45 or 48 => ("🌫️", "Foggy"),
            51 or 53 or 55 => ("🌧️", "Drizzle"),
            61 or 63 or 65 => ("🌧️", "Rain"),
            71 or 73 or 75 => ("❄️", "Snow"),
            95 or 96 or 99 => ("⛈️", "Thunderstorm"),
            _ => ("❓", "Unknown")
        };
    }

    private void UpdateMap(double lat, double lon)
    {
        try
        {
            int zoom = 12;
            int n = (int)Math.Pow(2, zoom);
            int x = (int)(n * ((lon + 180) / 360));
            double latRad = lat * Math.PI / 180;
            int y = (int)(n * (1 - (Math.Log(Math.Tan(latRad) + 1 / Math.Cos(latRad)) / Math.PI)) / 2);
            string tileUrl = $"https://tile.openstreetmap.org/{zoom}/{x}/{y}.png";
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(tileUrl);
            bitmap.EndInit();
            MapBrush.ImageSource = bitmap;
        }
        catch { }
    }
    
    private void SetStatus(string msg)
    {
        if (HeroConditionText != null) HeroConditionText.Text = msg;
        if (DetailConditionText != null) DetailConditionText.Text = msg;
    }

    private async Task FetchAQI()
    {
        try
        {
            string url = $"https://air-quality-api.open-meteo.com/v1/air-quality?latitude={_lat}&longitude={_lon}&current=us_aqi";
            string response = await client.GetStringAsync(url);
            using JsonDocument doc = JsonDocument.Parse(response);
            int aqi = doc.RootElement.GetProperty("current").GetProperty("us_aqi").GetInt32();

            HeroAqiBadge.Visibility = Visibility.Visible;
            HeroAqiText.Text = $"AQI {aqi}";
            DetailAqiText.Text = $"{aqi}";
            
            Color badgeColor;
            if (aqi <= 50) badgeColor = Color.FromRgb(46, 204, 113);      
            else if (aqi <= 100) badgeColor = Color.FromRgb(241, 196, 15); 
            else if (aqi <= 150) badgeColor = Color.FromRgb(230, 126, 34); 
            else if (aqi <= 200) badgeColor = Color.FromRgb(231, 76, 60);  
            else if (aqi <= 300) badgeColor = Color.FromRgb(155, 89, 182); 
            else badgeColor = Color.FromRgb(142, 68, 173);                 

            HeroAqiBadge.Background = new SolidColorBrush(badgeColor);
            DetailAqiText.Foreground = new SolidColorBrush(badgeColor);
        }
        catch
        {
            HeroAqiBadge.Visibility = Visibility.Collapsed;
            DetailAqiText.Text = "--";
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) 
    {
        await Task.WhenAll(FetchWeather(), FetchAQI());
    }







    private void ToggleSearch()
    {
        if (SearchBox.Visibility == Visibility.Visible)
        {
            SearchBox.Visibility = Visibility.Collapsed;
            if (HeroGrid.Visibility == Visibility.Visible) HeroLocationText.Visibility = Visibility.Visible;
            if (DetailGrid.Visibility == Visibility.Visible) DetailLocationText.Visibility = Visibility.Visible;
        }
        else
        {
            SearchBox.Visibility = Visibility.Visible;
            HeroLocationText.Visibility = Visibility.Collapsed;
            DetailLocationText.Visibility = Visibility.Collapsed;
            SearchBox.Text = "";
            SearchBox.Focus();
        }
    }

    private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            string query = SearchBox.Text.Trim();
            if (!string.IsNullOrEmpty(query))
            {
                await SearchCity(query);
                ToggleSearch();
            }
        }
    }

    private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (SearchBox.Visibility == Visibility.Visible) ToggleSearch();
    }

    private void SearchToggle_Click(object sender, RoutedEventArgs e) => ToggleSearch();

    private async Task SearchCity(string cityName)
    {
        try
        {
            SetStatus("Searching...");
            string url = $"https://geocoding-api.open-meteo.com/v1/search?name={cityName}&count=1&language=en&format=json";
            string response = await client.GetStringAsync(url);
            using JsonDocument doc = JsonDocument.Parse(response);
            if (doc.RootElement.TryGetProperty("results", out JsonElement results) && results.GetArrayLength() > 0)
            {
                JsonElement first = results[0];
                _cityName = first.GetProperty("name").GetString();
                if(first.TryGetProperty("country", out JsonElement countryJson)) _countryName = countryJson.GetString();
                
                _lat = first.GetProperty("latitude").GetDouble();
                _lon = first.GetProperty("longitude").GetDouble();
                await FetchWeather();
            }
            else SetStatus("City not found");
        }
        catch { SetStatus("Search Error"); }
    }

    private void SetSize_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item && double.TryParse(item.Tag.ToString(), out double size))
        {
            this.Width = size;
            this.Height = size;
        }
    }

    private string _configPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinWidgets", "weather_config.json");

    private void Startup_Click(object sender, RoutedEventArgs e) => SetStartup(StartupItem.IsChecked);
    
    private void SetStartup(bool enable)
    {
        try
        {
            string keyName = "WeatherWidget";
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
            var data = new { Top = this.Top, Left = this.Left, Locked = _isLocked };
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
                StartupItem.IsChecked = key.GetValue("WeatherWidget") != null;

            if (System.IO.File.Exists(_configPath))
            {
                var json = System.IO.File.ReadAllText(_configPath);
                using (var doc = System.Text.Json.JsonDocument.Parse(json))
                {
                    var root = doc.RootElement;
                    if(root.TryGetProperty("Top", out var t)) this.Top = t.GetDouble();
                    if(root.TryGetProperty("Left", out var l)) this.Left = l.GetDouble();
                    if(root.TryGetProperty("Locked", out var lo)) _isLocked = lo.GetBoolean();
                }
            }
        }
        catch { }
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();


    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TOOLWINDOW);
    }
    
    private bool _isLocked = false;
    private void Lock_Checked(object sender, RoutedEventArgs e) => _isLocked = true;
    private void Lock_Unchecked(object sender, RoutedEventArgs e) => _isLocked = false;

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (!_isLocked) DragMove();
    }

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
}
