using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace RandomVideoPopup
{
    public partial class PlaybackWindow : Window
    {
        private readonly string _videoPath;
        private readonly double _volume;
        private readonly double _sizePercent;
        private readonly string _positionMode;
        private readonly Random _random = new Random();

        public PlaybackWindow(string videoPath, double volume, double sizePercent, string positionMode)
        {
            InitializeComponent();

            _videoPath = videoPath;
            _volume = volume;
            _sizePercent = sizePercent;
            _positionMode = positionMode;

            Player.Source = new Uri(_videoPath);
            Player.Volume = _volume;
        }

        private void Player_MediaOpened(object sender, RoutedEventArgs e)
        {
            double videoWidth = Player.NaturalVideoWidth;
            double videoHeight = Player.NaturalVideoHeight;

            if (videoWidth <= 0 || videoHeight <= 0)
            {
                // Can't render layout without dimensions (e.g. audio-only)
                Close();
                return;
            }

            // Get screen bounds
            double screenWidth = SystemParameters.PrimaryScreenWidth;
            double screenHeight = SystemParameters.PrimaryScreenHeight;

            // Calculate width and height based on sizePercent
            double targetWidth = screenWidth * (_sizePercent / 100.0);
            double aspectRatio = videoWidth / videoHeight;
            double targetHeight = targetWidth / aspectRatio;

            // Apply size
            Width = targetWidth;
            Height = targetHeight;

            // Determine Position
            double left = 0;
            double top = 0;

            switch (_positionMode)
            {
                case "Random":
                    left = _random.Next(0, Math.Max(1, (int)(screenWidth - targetWidth)));
                    top = _random.Next(0, Math.Max(1, (int)(screenHeight - targetHeight)));
                    break;
                case "Top-Left":
                    left = 0;
                    top = 0;
                    break;
                case "Top-Right":
                    left = screenWidth - targetWidth;
                    top = 0;
                    break;
                case "Bottom-Left":
                    left = 0;
                    top = screenHeight - targetHeight;
                    break;
                case "Bottom-Right":
                    left = screenWidth - targetWidth;
                    top = screenHeight - targetHeight;
                    break;
                case "Center":
                default:
                    left = (screenWidth - targetWidth) / 2.0;
                    top = (screenHeight - targetHeight) / 2.0;
                    break;
            }

            Left = left;
            Top = top;

            // Visual fade-in
            var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(200));
            BeginAnimation(OpacityProperty, fadeIn);
        }

        private void Player_MediaEnded(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Player_MediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            System.Windows.MessageBox.Show($"Failed to play video: {e.ErrorException.Message}", 
                "Playback Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        }
    }
}
