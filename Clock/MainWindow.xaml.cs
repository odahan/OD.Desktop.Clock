using System;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;


namespace Clock
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct WIN32Rectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public partial class MainWindow : Window
    {
        private const string StartupKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "ClockAppENAXOS";

        private const uint MonitorDefaultToNearest = 2;
        private const int MdtEffectiveDpi = 0;

        private readonly DispatcherTimer _saveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(750)
        };

        public ClockViewModel ViewModel { get; } = new ClockViewModel();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = ViewModel;

            ContextMenu.PlacementTarget = this;
            ContextMenu.Opened += ContextMenu_Opened;

            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
            MouseDown += MainWindow_MouseDown;
            SizeChanged += MainWindow_SizeChanged;
            LocationChanged += MainWindow_LocationChanged;
            _saveTimer.Tick += SaveTimer_Tick;

            ((INotifyPropertyChanged)Clock.Properties.Settings.Default).PropertyChanged += Settings_PropertyChanged;

            ViewModel.IsStartupEnabled = IsStartupEnabled();
            UpdateDateFormatMenu();
        }

        public void ShowAndActivate()
        {
            if (!IsVisible)
                Show();

            ClampToVirtualScreen();
            Activate();
            Focus();
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var helper = new WindowInteropHelper(this);
            IntPtr handle = helper.Handle;

            HwndSource source = HwndSource.FromHwnd(handle);
            source?.AddHook(HwndMessageHook);

            var exStyle = (int)WindowStylesInterop.GetWindowLong(handle, (int)WindowStylesInterop.GetWindowLongFields.GWL_EXSTYLE);
            exStyle |= (int)WindowStylesInterop.ExtendedWindowStyles.WS_EX_TOOLWINDOW;
            WindowStylesInterop.SetWindowLong(handle, (int)WindowStylesInterop.GetWindowLongFields.GWL_EXSTYLE, (IntPtr)exStyle);

            ClampToVirtualScreen();
            UpdateClockWidth();
            UpdateBackground();
            Activate();
            Focus();

            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            ((INotifyPropertyChanged)Clock.Properties.Settings.Default).PropertyChanged -= Settings_PropertyChanged;
            _saveTimer.Stop();
            Clock.Properties.Settings.Default.Save();
            TrayIcon?.Dispose();
        }

        private void Settings_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(Properties.Settings.TimeFontSize):
                case nameof(Properties.Settings.TimeFontFamily):
                    // Let the bindings apply the new font before measuring.
                    Dispatcher.BeginInvoke(new Action(UpdateClockWidth));
                    break;

                case nameof(Properties.Settings.DateFormat):
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        UpdateDateFormatMenu();
                        ViewModel.Refresh();
                        UpdateClockWidth();
                    }));
                    break;

                case nameof(Properties.Settings.BackgroundEnabled):
                case nameof(Properties.Settings.BackgroundOpacity):
                    UpdateBackground();
                    break;
            }
        }

        /// <summary>
        /// Freezes the width of the clock text so that the current time never
        /// resizes the widget: only the font size (or family) does. The width is
        /// the widest text the clock can display for the whole year, so a new
        /// second, a new day or a new month never changes the window size either.
        /// </summary>
        private void UpdateClockWidth()
        {
            if (ClockText == null || ClockText.FontSize <= 0)
                return;

            var typeface = new Typeface(
                ClockText.FontFamily,
                ClockText.FontStyle,
                ClockText.FontWeight,
                ClockText.FontStretch);

            double fontSize = ClockText.FontSize;
            double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            char widestDigit = FindWidestDigit(typeface, fontSize, pixelsPerDip);

            string format = Properties.Settings.Default.DateFormat;
            if (string.IsNullOrWhiteSpace(format))
                format = "F";

            double width = 0;
            var culture = CultureInfo.CurrentCulture;
            var day = new DateTime(2000, 1, 1);

            for (int i = 0; i < 366; i++)
            {
                string text = ClockTextFormatter.Format(day.AddDays(i), format, culture);

                width = Math.Max(width, MeasureText(ReplaceDigits(text, widestDigit), typeface, fontSize, pixelsPerDip));
            }

            ClockText.MinWidth = Math.Ceiling(width) + 2;
        }

        /// <summary>
        /// Some fonts (for example DIGITAL-7) draw a narrow "1". Using the widest
        /// digit in the measured sample makes the width independent of the value.
        /// </summary>
        private static char FindWidestDigit(Typeface typeface, double fontSize, double pixelsPerDip)
        {
            char widest = '0';
            double widestWidth = -1;

            for (char digit = '0'; digit <= '9'; digit++)
            {
                double width = MeasureText(digit.ToString(), typeface, fontSize, pixelsPerDip);
                if (width > widestWidth)
                {
                    widestWidth = width;
                    widest = digit;
                }
            }

            return widest;
        }

        private static string ReplaceDigits(string text, char replacement)
        {
            char[] characters = text.ToCharArray();
            for (int i = 0; i < characters.Length; i++)
            {
                if (char.IsDigit(characters[i]))
                    characters[i] = replacement;
            }

            return new string(characters);
        }

        private static double MeasureText(string text, Typeface typeface, double fontSize, double pixelsPerDip)
        {
            var formattedText = new FormattedText(
                text,
                CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                typeface,
                fontSize,
                Brushes.Black,
                pixelsPerDip);

            return formattedText.WidthIncludingTrailingWhitespace;
        }

        private void MainWindow_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }

        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ClampToVirtualScreen();
        }

        private void MainWindow_LocationChanged(object sender, EventArgs e)
        {
            ScheduleSave();
        }

        private void SaveTimer_Tick(object sender, EventArgs e)
        {
            _saveTimer.Stop();
            Clock.Properties.Settings.Default.Save();
        }

        private void ScheduleSave()
        {
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(ClampToVirtualScreen));
        }

        /// <summary>
        /// Keeps the widget inside the virtual desktop. The size itself is driven
        /// by the font size (SizeToContent), never by the screen size.
        /// </summary>
        private void ClampToVirtualScreen()
        {
            if (double.IsNaN(Left) || double.IsNaN(Top) || ActualWidth <= 0 || ActualHeight <= 0)
                return;

            double minLeft = SystemParameters.VirtualScreenLeft;
            double minTop = SystemParameters.VirtualScreenTop;
            double maxLeft = minLeft + SystemParameters.VirtualScreenWidth - ActualWidth;
            double maxTop = minTop + SystemParameters.VirtualScreenHeight - ActualHeight;

            Left = Math.Max(minLeft, Math.Min(Left, maxLeft));
            Top = Math.Max(minTop, Math.Min(Top, maxTop));
        }

        private IntPtr HwndMessageHook(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam, ref bool bHandled)
        {
            const int WM_MOVING = 0x0216;

            if (msg == WM_MOVING)
            {
                // WM_MOVING works in physical pixels, so use the Win32 virtual
                // screen instead of the DIP-based WPF system parameters.
                var rect = (WIN32Rectangle)Marshal.PtrToStructure(lParam, typeof(WIN32Rectangle));
                System.Drawing.Rectangle bounds = SystemInformation.VirtualScreen;

                int width = rect.Right - rect.Left;
                int height = rect.Bottom - rect.Top;

                int left = Math.Max(bounds.Left, Math.Min(rect.Left, bounds.Right - width));
                int top = Math.Max(bounds.Top, Math.Min(rect.Top, bounds.Bottom - height));

                if (left != rect.Left || top != rect.Top)
                {
                    rect.Left = left;
                    rect.Top = top;
                    rect.Right = left + width;
                    rect.Bottom = top + height;
                    Marshal.StructureToPtr(rect, lParam, true);
                    bHandled = true;
                }
            }

            return IntPtr.Zero;
        }

        private void QuitCommandOnExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            System.Windows.Application.Current.Shutdown();
        }

        private void Quit_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Application.Current.Shutdown();
        }

        private void CommandOnCanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = true;
            e.Handled = true;
        }

        private void ToggleTopmostOnExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            Properties.Settings.Default.Topmost = !Properties.Settings.Default.Topmost;
            Properties.Settings.Default.Save();
        }

        private void ToggleTopmost_Click(object sender, RoutedEventArgs e)
        {
            Properties.Settings.Default.Topmost = !Properties.Settings.Default.Topmost;
            Properties.Settings.Default.Save();
        }

        private void ChangeFontColor_Click(object sender, RoutedEventArgs e)
        {
            ChangeFontColorOnExecuted(sender, null);
        }

        private void ChangeFont_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new System.Windows.Forms.FontDialog())
            {
                try
                {
                    var family = new System.Drawing.FontFamily(Properties.Settings.Default.TimeFontFamily);
                    float size = 80f;
                    float.TryParse(Properties.Settings.Default.TimeFontSize, out size);
                    dialog.Font = new System.Drawing.Font(family, size > 0 ? size : 80f);
                }
                catch
                {
                }

                dialog.ShowEffects = false;
                dialog.FontMustExist = true;

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    Properties.Settings.Default.TimeFontFamily = dialog.Font.FontFamily.Name;
                    Properties.Settings.Default.TimeFontSize = (dialog.Font.Size * 4.0 / 3.0).ToString("0.##");
                    Properties.Settings.Default.Save();
                    Dispatcher.BeginInvoke(new Action(UpdateClockWidth));
                }
            }
        }

        private void ChangeFontColorOnExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            var colorPickerWindow = new ColorPickerWindow { Owner = this };
            SetColorPickerWindowPosition(colorPickerWindow);

            if (colorPickerWindow.ShowDialog() == true)
            {
                Color? color = colorPickerWindow.SelectedColor;
                if (color.HasValue)
                {
                    var brush = new SolidColorBrush(color.Value);
                    string colorString = new BrushConverter().ConvertToString(brush);
                    if (!string.IsNullOrEmpty(colorString))
                    {
                        Properties.Settings.Default.TimeColor = colorString;
                        Properties.Settings.Default.Save();
                    }
                }
            }
        }

        /// <summary>
        /// Opens the color dialog right next to the menu the user just clicked,
        /// instead of next to the (possibly very wide) clock window.
        /// </summary>
        private void SetColorPickerWindowPosition(Window colorPickerWindow)
        {
            System.Drawing.Point cursor = System.Windows.Forms.Cursor.Position;
            Screen screen = Screen.FromPoint(cursor);
            System.Drawing.Rectangle work = screen.WorkingArea;

            double scaleX;
            double scaleY;

            IntPtr monitor = MonitorFromPoint(
                new NativePoint { X = cursor.X, Y = cursor.Y },
                MonitorDefaultToNearest);

            if (monitor != IntPtr.Zero &&
                GetDpiForMonitor(monitor, MdtEffectiveDpi, out uint dpiX, out uint dpiY) == 0)
            {
                scaleX = dpiX / 96.0;
                scaleY = dpiY / 96.0;
            }
            else
            {
                DpiScale dpi = VisualTreeHelper.GetDpi(this);
                scaleX = dpi.DpiScaleX;
                scaleY = dpi.DpiScaleY;
            }

            int width = (int)Math.Round(colorPickerWindow.Width * scaleX);
            int height = (int)Math.Round(colorPickerWindow.Height * scaleY);
            const int gap = 12;

            int left = cursor.X + gap;
            int top = cursor.Y + gap;

            if (left + width > work.Right)
                left = cursor.X - width - gap;

            if (top + height > work.Bottom)
                top = work.Bottom - height;

            if (left < work.Left)
                left = work.Left;

            if (top < work.Top)
                top = work.Top;

            colorPickerWindow.Left = left / scaleX;
            colorPickerWindow.Top = top / scaleY;
        }

        private void DateFormat_Click(object sender, RoutedEventArgs e)
        {
            var menuItem = sender as System.Windows.Controls.MenuItem;
            if (menuItem == null || !(menuItem.Tag is string format))
                return;

            // The settings change handler refreshes the text and the frozen
            // width once the click has been processed.
            Properties.Settings.Default.DateFormat = format;
            Properties.Settings.Default.Save();

            // Update the Custom format TextBox to reflect the newly selected preset.
            CustomFormatTextBox?.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (CustomFormatTextBox != null)
                {
                    CustomFormatTextBox.Text = format;
                    // Keep the ViewModel in sync too.
                    ViewModel.CustomFormat = format;
                }
            }));

            // Clicking the current format unchecks it automatically; restore
            // the check mark right away.
            UpdateDateFormatMenu();
        }

        private void ContextMenu_Opened(object sender, RoutedEventArgs e)
        {
            UpdateDateFormatMenu();
        }

        private void UpdateDateFormatMenu()
        {
            if (DateFormatMenuItem == null)
                return;

            string current = Properties.Settings.Default.DateFormat;

            foreach (object item in DateFormatMenuItem.Items)
            {
                if (item is System.Windows.Controls.MenuItem menuItem &&
                    menuItem.Tag is string format)
                {
                    menuItem.IsChecked = string.Equals(format, current, StringComparison.Ordinal);
                }
            }
        }

        private void UpdateBackground()
        {
            if (BackgroundBorder == null)
                return;

            double opacity = Properties.Settings.Default.BackgroundEnabled
                ? Properties.Settings.Default.BackgroundOpacity / 100.0
                : 0.0;

            BackgroundBorder.Opacity = Math.Max(0.0, Math.Min(1.0, opacity));
        }

        private void TaskbarIcon_TrayLeftMouseDown(object sender, RoutedEventArgs e)
        {
            ShowAndActivate();
        }

        private void TaskbarIcon_TrayRightMouseDown(object sender, RoutedEventArgs e)
        {
            ContextMenu.IsOpen = true;
        }

        private void ToggleStartup_Click(object sender, RoutedEventArgs e)
        {
            var menuItem = sender as System.Windows.Controls.MenuItem;
            if (menuItem == null)
                return;

            try
            {
                SetStartup(menuItem.IsChecked);
            }
            finally
            {
                // Always reflect the real state, even if the registry write failed.
                ViewModel.IsStartupEnabled = IsStartupEnabled();
                menuItem.IsChecked = ViewModel.IsStartupEnabled;
            }
        }

        private static string ExecutablePath
        {
            get
            {
                string path = Environment.ProcessPath;

                if (string.IsNullOrEmpty(path))
                    path = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;

                return path;
            }
        }

        private void SetStartup(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(StartupKey))
                {
                    if (key == null)
                        throw new InvalidOperationException("The startup registry key is not accessible.");

                    if (enable)
                        key.SetValue(AppName, $"\"{ExecutablePath}\"");
                    else
                        key.DeleteValue(AppName, false);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Failed to set startup: {ex.Message}");
            }
        }

        private bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupKey, false))
                {
                    string value = key?.GetValue(AppName) as string;
                    if (string.IsNullOrEmpty(value))
                        return false;

                    return string.Equals(value, $"\"{ExecutablePath}\"", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(NativePoint pt, uint dwFlags);

        [DllImport("Shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);
    }
}
