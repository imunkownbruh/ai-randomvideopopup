using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace RandomVideoPopup
{
    public partial class MainWindow : Window
    {
        private AppSettings _settings;
        private DispatcherTimer? _countdownTimer;
        private double _secondsRemaining;
        private readonly Random _random = new Random();
        private bool _isTimerActive;
        private WinForms.NotifyIcon? _notifyIcon;
        private bool _isShuttingDown;

        public MainWindow()
        {
            InitializeComponent();
            _settings = AppSettings.Load();
            ApplySettingsToUI();
            InitializeTrayIcon();
            
            // Set up state change for minimize-to-tray
            StateChanged += MainWindow_StateChanged;
            Closing += MainWindow_Closing;
        }

        private void ApplySettingsToUI()
        {
            VideoPathText.Text = _settings.VideoPath;
            VolumeSlider.Value = _settings.Volume * 100;
            VolumeValueText.Text = $"{(int)(_settings.Volume * 100)}%";
            
            SizeSlider.Value = _settings.VideoSizePercent;
            SizeValueText.Text = $"{(int)_settings.VideoSizePercent}%";

            // Set Position Combobox
            for (int i = 0; i < PositionComboBox.Items.Count; i++)
            {
                if (PositionComboBox.Items[i] is ComboBoxItem item && item.Content.ToString() == _settings.PositionMode)
                {
                    PositionComboBox.SelectedIndex = i;
                    break;
                }
            }

            // Set Interval Unit
            if (_settings.IntervalUnit == "Minutes")
            {
                RadioMinutes.IsChecked = true;
            }
            else
            {
                RadioSeconds.IsChecked = true;
            }

            AdjustSliderRanges();

            // Set values after range adjustment to avoid coercing issues
            MinIntervalSlider.Value = _settings.MinInterval;
            MaxIntervalSlider.Value = _settings.MaxInterval;
            
            MinIntervalValueText.Text = ((int)_settings.MinInterval).ToString();
            MaxIntervalValueText.Text = ((int)_settings.MaxInterval).ToString();

            TrayCheckBox.IsChecked = _settings.MinimizeToTray;
        }

        private void SaveSettingsFromUI()
        {
            _settings.VideoPath = VideoPathText.Text;
            _settings.Volume = VolumeSlider.Value / 100.0;
            _settings.VideoSizePercent = SizeSlider.Value;
            
            if (PositionComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                _settings.PositionMode = selectedItem.Content.ToString() ?? "Center";
            }

            _settings.IntervalUnit = RadioSeconds.IsChecked == true ? "Seconds" : "Minutes";
            _settings.MinInterval = MinIntervalSlider.Value;
            _settings.MaxInterval = MaxIntervalSlider.Value;
            _settings.MinimizeToTray = TrayCheckBox.IsChecked == true;

            _settings.Save();
        }

        private void AdjustSliderRanges()
        {
            if (RadioSeconds.IsChecked == true)
            {
                // Seconds Mode
                MinIntervalSlider.Minimum = 5;
                MinIntervalSlider.Maximum = 300;
                MaxIntervalSlider.Minimum = 5;
                MaxIntervalSlider.Maximum = 600;
                
                MinIntervalUnitText.Text = "s";
                MaxIntervalUnitText.Text = "s";
            }
            else
            {
                // Minutes Mode
                MinIntervalSlider.Minimum = 1;
                MinIntervalSlider.Maximum = 60;
                MaxIntervalSlider.Minimum = 1;
                MaxIntervalSlider.Maximum = 120;

                MinIntervalUnitText.Text = "m";
                MaxIntervalUnitText.Text = "m";
            }
        }

        private void InitializeTrayIcon()
        {
            try
            {
                _notifyIcon = new WinForms.NotifyIcon();
                _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
                _notifyIcon.Text = "Random Video Overlay";
                _notifyIcon.Visible = true;
                _notifyIcon.DoubleClick += (s, e) => RestoreWindow();

                var contextMenu = new WinForms.ContextMenuStrip();
                contextMenu.Items.Add("Open Settings", null, (s, e) => RestoreWindow());
                
                var startStopItem = new WinForms.ToolStripMenuItem("Start Timer", null, (s, e) => ToggleTimer());
                contextMenu.Items.Add(startStopItem);
                
                contextMenu.Items.Add("Test Popup", null, (s, e) => TriggerPopup(true));
                contextMenu.Items.Add("-");
                contextMenu.Items.Add("Exit", null, (s, e) => ShutdownApp());
                
                _notifyIcon.ContextMenuStrip = contextMenu;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to initialize tray icon: {ex.Message}");
            }
        }

        private void ToggleTimer()
        {
            if (_isTimerActive)
            {
                StopTimer();
            }
            else
            {
                StartTimer();
            }
        }

        private void StartTimer()
        {
            if (string.IsNullOrEmpty(VideoPathText.Text) || !File.Exists(VideoPathText.Text))
            {
                System.Windows.MessageBox.Show("Please choose a valid video file first.", "No Video Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveSettingsFromUI();
            _isTimerActive = true;
            CalculateAndStartCountdown();
        }

        private void CalculateAndStartCountdown()
        {
            double min = _settings.MinInterval;
            double max = _settings.MaxInterval;

            if (min > max)
            {
                // Swap to keep logically correct
                double temp = min;
                min = max;
                max = temp;
                
                // Sync sliders
                MinIntervalSlider.Value = min;
                MaxIntervalSlider.Value = max;
            }

            double randomInterval = _random.NextDouble() * (max - min) + min;
            
            // Convert to seconds
            if (_settings.IntervalUnit == "Minutes")
            {
                _secondsRemaining = Math.Round(randomInterval * 60);
            }
            else
            {
                _secondsRemaining = Math.Round(randomInterval);
            }

            _countdownTimer?.Stop();
            _countdownTimer = new DispatcherTimer();
            _countdownTimer.Interval = TimeSpan.FromSeconds(1);
            _countdownTimer.Tick += CountdownTimer_Tick;
            _countdownTimer.Start();

            UpdateUIStatus(true);
            UpdateCountdownDisplay();
        }

        private void StopTimer()
        {
            _isTimerActive = false;
            _countdownTimer?.Stop();
            UpdateUIStatus(false);
        }

        private void CountdownTimer_Tick(object? sender, EventArgs e)
        {
            if (_secondsRemaining > 0)
            {
                _secondsRemaining--;
                UpdateCountdownDisplay();
            }
            else
            {
                _countdownTimer?.Stop();
                CountdownText.Text = "Popping up video...";
                TriggerPopup(false);
            }
        }

        private void TriggerPopup(bool isTest)
        {
            string videoPath = VideoPathText.Text;
            if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath))
            {
                StopTimer();
                return;
            }

            // Create playback window
            var playbackWindow = new PlaybackWindow(videoPath, _settings.Volume, _settings.VideoSizePercent, _settings.PositionMode);
            
            playbackWindow.Closed += (s, e) =>
            {
                if (_isTimerActive && !isTest)
                {
                    // Calculate and start next countdown
                    CalculateAndStartCountdown();
                }
                else if (!isTest)
                {
                    UpdateUIStatus(false);
                }
            };
            
            playbackWindow.Show();
        }

        private void UpdateCountdownDisplay()
        {
            TimeSpan time = TimeSpan.FromSeconds(_secondsRemaining);
            string formatted = time.TotalHours >= 1 
                ? time.ToString(@"hh\:mm\:ss") 
                : time.ToString(@"mm\:ss");
            
            CountdownText.Text = $"Next overlay in: {formatted}";
            
            if (_notifyIcon != null)
            {
                _notifyIcon.Text = $"Video Overlay (Active - Next in {formatted})";
            }
        }

        private void UpdateUIStatus(bool active)
        {
            if (active)
            {
                StatusLight.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129)); // Green
                StatusText.Text = "Timer Active";
                StatusText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
                StartStopButton.Content = "Stop Timer";
                
                var dangerBrush = (LinearGradientBrush)FindResource("DangerGradient");
                StartStopButton.Background = dangerBrush;

                // Disable edits while running to avoid timer sync issues
                VideoPathText.IsEnabled = false;
                BrowseButton.IsEnabled = false;
                MinIntervalSlider.IsEnabled = false;
                MaxIntervalSlider.IsEnabled = false;
                RadioSeconds.IsEnabled = false;
                RadioMinutes.IsEnabled = false;
                PositionComboBox.IsEnabled = false;
                
                if (_notifyIcon != null)
                {
                    var item = _notifyIcon.ContextMenuStrip?.Items[1] as WinForms.ToolStripMenuItem;
                    if (item != null) item.Text = "Stop Timer";
                }
            }
            else
            {
                StatusLight.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68)); // Red
                StatusText.Text = "Timer Stopped";
                StatusText.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(156, 163, 175));
                StartStopButton.Content = "Start Timer";
                
                var successBrush = (LinearGradientBrush)FindResource("SuccessGradient");
                StartStopButton.Background = successBrush;

                CountdownText.Text = "Timer is inactive. Start it to begin overlays.";

                // Re-enable edits
                VideoPathText.IsEnabled = true;
                BrowseButton.IsEnabled = true;
                MinIntervalSlider.IsEnabled = true;
                MaxIntervalSlider.IsEnabled = true;
                RadioSeconds.IsEnabled = true;
                RadioMinutes.IsEnabled = true;
                PositionComboBox.IsEnabled = true;

                if (_notifyIcon != null)
                {
                    _notifyIcon.Text = "Random Video Overlay";
                    var item = _notifyIcon.ContextMenuStrip?.Items[1] as WinForms.ToolStripMenuItem;
                    if (item != null) item.Text = "Start Timer";
                }
            }
        }

        private void RestoreWindow()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        private void ShutdownApp()
        {
            _isShuttingDown = true;
            _notifyIcon?.Dispose();
            System.Windows.Application.Current.Shutdown();
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized && TrayCheckBox.IsChecked == true)
            {
                Hide();
            }
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_isShuttingDown)
            {
                if (TrayCheckBox.IsChecked == true)
                {
                    e.Cancel = true;
                    Hide();
                    
                    // Show a balloon tip first time they minimize to let them know it's in the tray
                    _notifyIcon?.ShowBalloonTip(3000, "Random Video Overlay", "The app is running in the background. Double-click the tray icon to restore.", WinForms.ToolTipIcon.Info);
                }
                else
                {
                    ShutdownApp();
                }
            }
        }

        // --- Event Handlers ---

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Select Overlay Video",
                Filter = "Video Files|*.mp4;*.avi;*.mkv;*.mov;*.wmv|All Files|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                VideoPathText.Text = openFileDialog.FileName;
                SaveSettingsFromUI();
            }
        }

        private void StartStopButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleTimer();
        }

        private void TestButton_Click(object sender, RoutedEventArgs e)
        {
            TriggerPopup(true);
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (VolumeValueText != null)
            {
                VolumeValueText.Text = $"{(int)e.NewValue}%";
            }
        }

        private void SizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (SizeValueText != null)
            {
                SizeValueText.Text = $"{(int)e.NewValue}%";
            }
        }

        private void MinIntervalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (MinIntervalValueText != null)
            {
                MinIntervalValueText.Text = ((int)e.NewValue).ToString();
                
                // Coerce Max value if Min is greater
                if (MaxIntervalSlider != null && e.NewValue > MaxIntervalSlider.Value)
                {
                    MaxIntervalSlider.Value = e.NewValue;
                }
            }
        }

        private void MaxIntervalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (MaxIntervalValueText != null)
            {
                MaxIntervalValueText.Text = ((int)e.NewValue).ToString();
                
                // Coerce Min value if Max is smaller
                if (MinIntervalSlider != null && e.NewValue < MinIntervalSlider.Value)
                {
                    MinIntervalSlider.Value = e.NewValue;
                }
            }
        }

        private void IntervalUnit_Changed(object sender, RoutedEventArgs e)
        {
            if (IsInitialized)
            {
                AdjustSliderRanges();
            }
        }

        private void PositionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Handled when starting/saving
        }

        private void TrayCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            // Handled when starting/saving
        }
    }
}