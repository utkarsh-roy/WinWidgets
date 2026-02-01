using System;
using Microsoft.Win32;
using System.IO;
using System.Linq;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Text.Json;

namespace WinWidgets;

public partial class NotesWindow : Window
{
    private string _folderPath = "";
    private string? _currentFile = null;
    private bool _ignoreSelectionChange = false;
    private bool _isLocked = false;

    private bool _isLoading = false;

    public NotesWindow()
    {
        InitializeComponent();
        
        // Set sensible default position
        this.Left = 100;
        
        LoadConfigAndStartup();

        Application.Current.SessionEnding += (s, e) => SaveConfig();
        this.Closed += (s, e) => SaveConfig();
        this.Top = 100;
        this.Opacity = 1; // Ensure visible
        
        try
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _folderPath = Path.Combine(appData, "WinWidgets", "Notes");
            Directory.CreateDirectory(_folderPath);

            Loaded += (s, e) => 
            { 
                try
                {
                    HideFromTaskbar(); 
                    RefreshFileList(); 
                    ApplyTheme(false); 
                    LoadConfigAndStartup();
                }
                catch (Exception ex) 
                { 
                    MessageBox.Show($"Startup Error: {ex.Message}"); 
                }
            };
        }
        catch (Exception ex)
        {
             MessageBox.Show($"Init Error: {ex.Message}");
        }
    }

    private void Header_MouseDown(object sender, MouseButtonEventArgs e)
    {
         if (e.LeftButton == MouseButtonState.Pressed && !_isLocked) this.DragMove();
    }

    private void RefreshFileList()
    {
        try
        {
            _ignoreSelectionChange = true;
            NoteSelector.Items.Clear();
            
            if (!Directory.Exists(_folderPath)) Directory.CreateDirectory(_folderPath);

            var files = Directory.GetFiles(_folderPath, "*.txt");
            if (files.Length == 0)
            {
                File.WriteAllText(Path.Combine(_folderPath, "Note 1.txt"), "");
                files = Directory.GetFiles(_folderPath, "*.txt");
            }

            foreach (var file in files)
            {
                NoteSelector.Items.Add(Path.GetFileNameWithoutExtension(file));
            }
            
            if (NoteSelector.Items.Count > 0) NoteSelector.SelectedIndex = 0;
            _ignoreSelectionChange = false;
            LoadSelectedNote();
        }
        catch { }
    }

    private void LoadSelectedNote()
    {
        try
        {
            if (NoteSelector.SelectedItem is string name)
            {
                _currentFile = Path.Combine(_folderPath, name + ".txt");
                if (File.Exists(_currentFile))
                {
                    _isLoading = true;
                    NoteBox.Text = File.ReadAllText(_currentFile);
                    _isLoading = false;
                }
            }
        }
        catch { }
    }

    private void AddNote_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string name = $"Note {NoteSelector.Items.Count + 1}";
            File.WriteAllText(Path.Combine(_folderPath, name + ".txt"), "");
            RefreshFileList();
            NoteSelector.SelectedItem = name;
        }
        catch { }
    }

    private void DeleteNote_Click(object sender, RoutedEventArgs e)
    {
        if (_currentFile != null && File.Exists(_currentFile))
        {
            if (MessageBox.Show("Delete this note?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    File.Delete(_currentFile);
                    RefreshFileList();
                }
                catch { }
            }
        }
    }

    private void NoteBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isLoading) return;
        if (_currentFile != null)
        {
            try { File.WriteAllText(_currentFile, NoteBox.Text); } catch {}
        }
    }

    private void NoteSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ignoreSelectionChange) LoadSelectedNote();
    }
    
    // THEMING
    private void Dark_Checked(object sender, RoutedEventArgs e) => ApplyTheme(true);
    private void Dark_Unchecked(object sender, RoutedEventArgs e) => ApplyTheme(false);

    private void ApplyTheme(bool isDark)
    {
        if (isDark)
        {
            MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E1E1E")); 
            MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333"));
            NoteBox.Foreground = Brushes.White;
            NoteBox.CaretBrush = Brushes.White;
            ToolbarBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#252526"));
        }
        else
        {
            // Post-it Yellow Logic
            MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFACD")); // LemonChiffon
            MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0"));
            NoteBox.Foreground = Brushes.Black;
            NoteBox.CaretBrush = Brushes.Black;
            ToolbarBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF59D")); // Darker Yellow
        }
    }

    private void Rename_Click(object sender, RoutedEventArgs e) 
    {
        // Simple rename via InputBox? Or minimal logic for now
        // Skipped for simplicity unless requested
    }
    
    private void Lock_Checked(object sender, RoutedEventArgs e) => _isLocked = true;
    private void Lock_Unchecked(object sender, RoutedEventArgs e) => _isLocked = false;
    private void Lock_Click(object sender, RoutedEventArgs e) { /* handled by checked/unchecked */ }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        SaveConfig();
        Close();
    }

    private string _configPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinWidgets", "notes_config.json");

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
            string keyName = "NotesWidget";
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
            var data = new { Top = this.Top, Left = this.Left, Locked = _isLocked, Dark = (NoteBox.Foreground == Brushes.White) };
            System.IO.File.WriteAllText(_configPath, System.Text.Json.JsonSerializer.Serialize(data));
        }
        catch { }
    }

    private void LoadConfigAndStartup()
    {
        try
        {
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                StartupItem.IsChecked = key.GetValue("NotesWidget") != null;

            if (System.IO.File.Exists(_configPath))
            {
                var json = System.IO.File.ReadAllText(_configPath);
                using (var doc = System.Text.Json.JsonDocument.Parse(json))
                {
                    var root = doc.RootElement;
                    if(root.TryGetProperty("Top", out var t)) this.Top = t.GetDouble();
                    if(root.TryGetProperty("Left", out var l)) this.Left = l.GetDouble();
                    if(root.TryGetProperty("Locked", out var lo)) _isLocked = lo.GetBoolean();
                    if(root.TryGetProperty("Dark", out var d)) ApplyTheme(d.GetBoolean());
                }
                 LockItem.IsChecked = _isLocked;
            }
        }
        catch { }
        
        AnimateEntrance();
    }

    private void AnimateEntrance()
    {
        // Animation disabled - Windows don't support RenderTransform
        // Just ensure the window is visible
        this.Opacity = 1;
    }

    // Resize handled natively via WindowChrome ResizeBorderThickness

    private void HideFromTaskbar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TOOLWINDOW);
    }
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
}
