using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Point = System.Windows.Point;
using Color = System.Windows.Media.Color;
using MessageBox = System.Windows.MessageBox;

namespace NeoClicker
{
    public partial class MainWindow : Window
    {
        // ================= WIN32 P/INVOKE SIGNATURES =================
        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetCursorPos(int x, int y);

        // Win32 Input structures
        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        // Win32 Mouse event flags
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;

        // Hotkey properties
        private const int HOTKEY_ID = 9000;
        private Key _currentHotkey = Key.F6;
        private bool _isRecordingHotkey = false;
        private HwndSource? _hwndSource;

        // AutoClicker Engine State
        private Thread? _clickingThread;
        private volatile bool _isRunning = false;
        private int _totalClicks = 0;

        // Brushes for Action Button
        private LinearGradientBrush? _startBrush;
        private LinearGradientBrush? _stopBrush;

        // System Tray Properties
        private System.Windows.Forms.NotifyIcon? _notifyIcon;
        private bool _isClosingFromTray = false;

        public MainWindow()
        {
            InitializeComponent();
            InitializeBrushes();
        }

        private void InitializeBrushes()
        {
            // Initialize modern gradients for Start/Stop states
            _startBrush = new LinearGradientBrush();
            _startBrush.StartPoint = new Point(0, 0);
            _startBrush.EndPoint = new Point(1, 1);
            _startBrush.GradientStops.Add(new GradientStop(Color.FromRgb(137, 180, 250), 0)); // #89B4FA
            _startBrush.GradientStops.Add(new GradientStop(Color.FromRgb(180, 190, 254), 1)); // #B4BEFE

            _stopBrush = new LinearGradientBrush();
            _stopBrush.StartPoint = new Point(0, 0);
            _stopBrush.EndPoint = new Point(1, 1);
            _stopBrush.GradientStops.Add(new GradientStop(Color.FromRgb(243, 139, 168), 0)); // #F38BA8
            _stopBrush.GradientStops.Add(new GradientStop(Color.FromRgb(231, 130, 132), 1)); // #E78284
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Hook window messages to capture global hotkeys
            var helper = new WindowInteropHelper(this);
            _hwndSource = HwndSource.FromHwnd(helper.Handle);
            _hwndSource?.AddHook(HwndHook);

            // Register default hotkey
            RegisterGlobalHotkey();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_isClosingFromTray)
            {
                _isRunning = false;
                UnregisterGlobalHotkey();
                _hwndSource?.RemoveHook(HwndHook);
                if (_notifyIcon != null)
                {
                    _notifyIcon.Visible = false;
                    _notifyIcon.Dispose();
                }
                return;
            }

            // Proposer à l'utilisateur de réduire dans la barre d'état ou fermer
            var result = MessageBox.Show(
                "Voulez-vous réduire NeoClicker dans la barre des tâches pour continuer à l'utiliser avec le raccourci ?\n\n• Oui : Réduire en arrière-plan (recommandé)\n• Non : Quitter complètement l'application\n• Annuler : Retourner à l'application",
                "NeoClicker - Quitter ?",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question,
                MessageBoxResult.Yes);

            if (result == MessageBoxResult.Yes)
            {
                e.Cancel = true;
                MinimizeToTray();
            }
            else if (result == MessageBoxResult.No)
            {
                _isRunning = false;
                UnregisterGlobalHotkey();
                _hwndSource?.RemoveHook(HwndHook);
                if (_notifyIcon != null)
                {
                    _notifyIcon.Visible = false;
                    _notifyIcon.Dispose();
                }
            }
            else
            {
                e.Cancel = true;
            }
        }

        private void MinimizeToTray()
        {
            this.Hide();

            if (_notifyIcon == null)
            {
                _notifyIcon = new System.Windows.Forms.NotifyIcon();
                
                // Charger l'icône de notification depuis le logo de l'application
                try
                {
                    var uri = new Uri("pack://application:,,,/logo.png");
                    var resourceStream = System.Windows.Application.GetResourceStream(uri);
                    if (resourceStream != null)
                    {
                        using (var stream = resourceStream.Stream)
                        using (var bitmap = new System.Drawing.Bitmap(stream))
                        {
                            IntPtr hIcon = bitmap.GetHicon();
                            _notifyIcon.Icon = System.Drawing.Icon.FromHandle(hIcon);
                        }
                    }
                    else
                    {
                        _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
                    }
                }
                catch
                {
                    _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
                }
                _notifyIcon.Text = "NeoClicker (Actif)";
                
                // Double-clic pour restaurer la fenêtre
                _notifyIcon.DoubleClick += (s, args) => RestoreFromTray();

                // Créer le menu contextuel
                var contextMenu = new System.Windows.Forms.ContextMenuStrip();
                
                var openItem = new System.Windows.Forms.ToolStripMenuItem("Ouvrir NeoClicker");
                openItem.Click += (s, args) => RestoreFromTray();
                
                var quitItem = new System.Windows.Forms.ToolStripMenuItem("Quitter");
                quitItem.Click += (s, args) => 
                {
                    _isClosingFromTray = true;
                    this.Close();
                };

                contextMenu.Items.Add(openItem);
                contextMenu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
                contextMenu.Items.Add(quitItem);

                _notifyIcon.ContextMenuStrip = contextMenu;
            }

            _notifyIcon.Visible = true;
            _notifyIcon.ShowBalloonTip(2000, "NeoClicker", "L'application reste active en arrière-plan. Appuyez sur votre raccourci clavier pour l'activer, ou double-cliquez ici pour la restaurer.", System.Windows.Forms.ToolTipIcon.Info);
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = WindowState.Normal;
            this.Activate();
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
            }
        }

        // ================= GLOBAL HOTKEY LOGIC =================

        private void RegisterGlobalHotkey()
        {
            var helper = new WindowInteropHelper(this);
            int vk = KeyInterop.VirtualKeyFromKey(_currentHotkey);
            bool success = RegisterHotKey(helper.Handle, HOTKEY_ID, 0, (uint)vk);
            if (!success)
            {
                MessageBox.Show("Impossible d'enregistrer le raccourci clavier. Choisissez une autre touche.", "NeoClicker - Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void UnregisterGlobalHotkey()
        {
            var helper = new WindowInteropHelper(this);
            UnregisterHotKey(helper.Handle, HOTKEY_ID);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;
            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                ToggleClicking();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void ToggleClicking()
        {
            if (_isRunning)
            {
                StopClicking();
            }
            else
            {
                StartClicking();
            }
        }

        // ================= CLICKER ENGINE =================

        private void StartClicking()
        {
            if (_isRunning) return;
            _isRunning = true;

            // 1. Parse click interval
            int hrs = ParseInput(TxtHours.Text);
            int mins = ParseInput(TxtMinutes.Text);
            int secs = ParseInput(TxtSeconds.Text);
            int ms = ParseInput(TxtMilliseconds.Text);

            double intervalMs = (hrs * 3600000.0) + (mins * 60000.0) + (secs * 1000.0) + ms;
            if (intervalMs < 1.0) intervalMs = 1.0; // Enforce minimum 1ms

            // 2. Parse configurations
            string button = (CmbMouseButton.SelectedItem as ComboBoxItem)?.Tag.ToString() ?? "Left";
            string clickType = (CmbClickType.SelectedItem as ComboBoxItem)?.Tag.ToString() ?? "Single";
            bool repeatInfinite = RadRepeatInfinite.IsChecked == true;
            int repeatTimes = repeatInfinite ? 0 : ParseInput(TxtRepeatTimes.Text);

            bool fixedPos = RadPosFixed.IsChecked == true;
            int posX = fixedPos ? ParseInput(TxtPosX.Text) : 0;
            int posY = fixedPos ? ParseInput(TxtPosY.Text) : 0;

            bool humanize = ChkHumanize.IsChecked == true;
            double humanizeVal = SldHumanize.Value;

            // 3. Update UI states
            UpdateUIState(true);

            // 4. Start the clicking engine thread
            _clickingThread = new Thread(() =>
            {
                int clickCounter = 0;
                Random rand = new Random();

                while (_isRunning)
                {
                    // Update cursor to target position if using Fixed Position
                    if (fixedPos)
                    {
                        SetCursorPos(posX, posY);
                    }

                    // Perform click event
                    PerformMouseClick(button, clickType);
                    clickCounter++;

                    // Update click stats in UI thread
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _totalClicks++;
                        LblClickCount.Text = _totalClicks.ToString();
                    }));

                    // Check if repeat counts are completed
                    if (!repeatInfinite && clickCounter >= repeatTimes)
                    {
                        _isRunning = false;
                        Dispatcher.BeginInvoke(new Action(() => StopClicking()));
                        break;
                    }

                    // Calculate delay with Humanization if enabled
                    double currentDelay = intervalMs;
                    if (humanize)
                    {
                        // Add/subtract random percentage of fluctuation
                        double fluctuation = (rand.NextDouble() * 2.0 - 1.0) * humanizeVal;
                        currentDelay = Math.Max(1.0, intervalMs + fluctuation);
                    }

                    // Precise delay execution
                    PrecisionDelay(currentDelay);
                }
            });

            _clickingThread.IsBackground = true;
            _clickingThread.Priority = ThreadPriority.Highest;
            _clickingThread.Start();
        }

        private void StopClicking()
        {
            _isRunning = false;
            UpdateUIState(false);
        }

        private void PrecisionDelay(double milliseconds)
        {
            Stopwatch sw = Stopwatch.StartNew();
            double ticks = milliseconds * Stopwatch.Frequency / 1000.0;
            while (sw.ElapsedTicks < ticks)
            {
                if (!_isRunning) break;

                double remainingTicks = ticks - sw.ElapsedTicks;
                double remainingMs = (remainingTicks * 1000.0) / Stopwatch.Frequency;

                if (remainingMs > 15.0)
                {
                    Thread.Sleep(5); // Sleep to let CPU breathe
                }
                else if (remainingMs > 2.0)
                {
                    Thread.Sleep(1);
                }
                else
                {
                    Thread.SpinWait(10); // Spin-wait for ultra-high-precision timing
                }
            }
        }

        private void PerformMouseClick(string button, string clickType)
        {
            uint downFlag = 0;
            uint upFlag = 0;

            switch (button)
            {
                case "Left":
                    downFlag = MOUSEEVENTF_LEFTDOWN;
                    upFlag = MOUSEEVENTF_LEFTUP;
                    break;
                case "Right":
                    downFlag = MOUSEEVENTF_RIGHTDOWN;
                    upFlag = MOUSEEVENTF_RIGHTUP;
                    break;
                case "Middle":
                    downFlag = MOUSEEVENTF_MIDDLEDOWN;
                    upFlag = MOUSEEVENTF_MIDDLEUP;
                    break;
            }

            SendMouseInput(downFlag);
            SendMouseInput(upFlag);

            if (clickType == "Double")
            {
                Thread.Sleep(20); // Small interval between double-clicks
                SendMouseInput(downFlag);
                SendMouseInput(upFlag);
            }
        }

        private void SendMouseInput(uint flags)
        {
            INPUT[] inputs = new INPUT[1];
            inputs[0] = new INPUT();
            inputs[0].type = 0; // INPUT_MOUSE
            inputs[0].u.mi.dx = 0;
            inputs[0].u.mi.dy = 0;
            inputs[0].u.mi.mouseData = 0;
            inputs[0].u.mi.dwFlags = flags;
            inputs[0].u.mi.time = 0;
            inputs[0].u.mi.dwExtraInfo = IntPtr.Zero;

            SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        // ================= UI INTERACTION & RESPONSIVENESS =================

        private void UpdateUIState(bool running)
        {
            if (running)
            {
                StatusLabel.Text = "[ Clics Actifs ]";
                StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(243, 139, 168)); // Red/pink status
                StatusDot.Background = new SolidColorBrush(Color.FromRgb(243, 139, 168));
                StatusDotShadow.Color = Color.FromRgb(243, 139, 168);

                BtnAction.Content = $"ARRÊTER ({_currentHotkey})";
                BtnAction.Background = _stopBrush;
                BtnActionGlow.Color = Color.FromRgb(243, 139, 168);

                // Disable inputs while running
                TxtHours.IsEnabled = false;
                TxtMinutes.IsEnabled = false;
                TxtSeconds.IsEnabled = false;
                TxtMilliseconds.IsEnabled = false;
                CmbMouseButton.IsEnabled = false;
                CmbClickType.IsEnabled = false;
                RadRepeatInfinite.IsEnabled = false;
                RadRepeatCount.IsEnabled = false;
                TxtRepeatTimes.IsEnabled = false;
                RadPosCurrent.IsEnabled = false;
                RadPosFixed.IsEnabled = false;
                TxtPosX.IsEnabled = false;
                TxtPosY.IsEnabled = false;
                ChkHumanize.IsEnabled = false;
                SldHumanize.IsEnabled = false;
                BtnHotkey.IsEnabled = false;
            }
            else
            {
                StatusLabel.Text = "[ Prêt ]";
                StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(166, 227, 161)); // Green status
                StatusDot.Background = new SolidColorBrush(Color.FromRgb(166, 227, 161));
                StatusDotShadow.Color = Color.FromRgb(166, 227, 161);

                BtnAction.Content = $"DÉMARRER ({_currentHotkey})";
                BtnAction.Background = _startBrush;
                BtnActionGlow.Color = Color.FromRgb(137, 180, 250);

                // Re-enable inputs
                TxtHours.IsEnabled = true;
                TxtMinutes.IsEnabled = true;
                TxtSeconds.IsEnabled = true;
                TxtMilliseconds.IsEnabled = true;
                CmbMouseButton.IsEnabled = true;
                CmbClickType.IsEnabled = true;
                RadRepeatInfinite.IsEnabled = true;
                RadRepeatCount.IsEnabled = true;
                TxtRepeatTimes.IsEnabled = true;
                RadPosCurrent.IsEnabled = true;
                RadPosFixed.IsEnabled = true;
                TxtPosX.IsEnabled = true;
                TxtPosY.IsEnabled = true;
                ChkHumanize.IsEnabled = true;
                SldHumanize.IsEnabled = true;
                BtnHotkey.IsEnabled = true;
            }
        }

        // ================= GENERAL EVENT HANDLERS =================

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnAction_Click(object sender, RoutedEventArgs e)
        {
            ToggleClicking();
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }

        private int ParseInput(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            return int.TryParse(text, out int result) ? result : 0;
        }

        private void ChkHumanize_Changed(object sender, RoutedEventArgs e)
        {
            // Handled via binding or direct toggle code
        }

        private void SldHumanize_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (LblHumanizeVal != null)
            {
                LblHumanizeVal.Text = $"{(int)e.NewValue} ms";
            }
        }

        // Coordinate picker launcher
        private void BtnPickPos_Click(object sender, RoutedEventArgs e)
        {
            // Minimize main window briefly to clear coordinates view
            this.Opacity = 0.1;
            
            var picker = new CoordinatePickerWindow();
            bool? result = picker.ShowDialog();
            
            if (result == true && picker.SelectedPoint.HasValue)
            {
                TxtPosX.Text = picker.SelectedPoint.Value.X.ToString();
                TxtPosY.Text = picker.SelectedPoint.Value.Y.ToString();
            }
            
            this.Opacity = 1.0;
        }

        // ================= HOTKEY RECORDER LOGIC =================

        private void BtnHotkey_Click(object sender, RoutedEventArgs e)
        {
            if (_isRecordingHotkey) return;

            _isRecordingHotkey = true;
            BtnHotkey.Content = "...";
            
            // Register PreviewKeyDown to intercept any key pressed
            this.PreviewKeyDown += MainWindow_PreviewKeyDown;
        }

        private void MainWindow_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            // Ignore standard modifier keys when clicked alone
            if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl ||
                e.Key == Key.LeftAlt || e.Key == Key.RightAlt ||
                e.Key == Key.LeftShift || e.Key == Key.RightShift ||
                e.Key == Key.LWin || e.Key == Key.RWin)
            {
                return;
            }

            e.Handled = true; // Consume event
            this.PreviewKeyDown -= MainWindow_PreviewKeyDown; // Unhook listener

            // Unregister current hotkey, apply new one, and re-register
            UnregisterGlobalHotkey();
            _currentHotkey = e.Key;
            RegisterGlobalHotkey();

            // Reset UI states
            _isRecordingHotkey = false;
            BtnHotkey.Content = _currentHotkey.ToString();
            BtnAction.Content = _isRunning ? $"ARRÊTER ({_currentHotkey})" : $"DÉMARRER ({_currentHotkey})";
        }
    }
}