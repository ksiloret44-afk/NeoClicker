using System;
using System.Windows;
using System.Windows.Input;

namespace NeoClicker
{
    public partial class CoordinatePickerWindow : Window
    {
        public System.Drawing.Point? SelectedPoint { get; private set; }

        public CoordinatePickerWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Focus window to capture keyboard input
            this.Focus();
        }

        private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            var wpfPoint = e.GetPosition(this);
            try
            {
                var screenPoint = PointToScreen(wpfPoint);
                CoordsText.Text = $"X: {(int)screenPoint.X}, Y: {(int)screenPoint.Y}";
            }
            catch
            {
                // Can happen during window close/initialize
            }
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                var wpfPoint = e.GetPosition(this);
                var screenPoint = PointToScreen(wpfPoint);
                SelectedPoint = new System.Drawing.Point((int)screenPoint.X, (int)screenPoint.Y);
                DialogResult = true;
                Close();
            }
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                SelectedPoint = null;
                DialogResult = false;
                Close();
            }
        }
    }
}
