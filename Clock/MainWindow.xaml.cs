using Microsoft.Win32;
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;


namespace Clock
{
    [StructLayout(LayoutKind.Sequential)]
    public struct WIN32Rectangle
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

        public ClockViewModel ViewModel { get; } = new ClockViewModel();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = ViewModel;
            Loaded += MainWindow_Loaded;
            MouseDown += MainWindow_MouseDown;
            SizeChanged += MainWindow_SizeChanged;

            ContextMenu.PlacementTarget = this;

            Focus();

            ViewModel.IsStartupEnabled = IsStartupEnabled();
        }

        private void SetStartup(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupKey, true))
                {
                    if (enable)
                    {
                        string exePath = Environment.GetCommandLineArgs()[0];
                        key.SetValue(AppName, $"\"{exePath}\"");
                    }
                    else
                    {
                        key.DeleteValue(AppName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Failed to set startup: {ex.Message}");
            }
        }

        private bool IsStartupEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupKey, false))
            {
                return key.GetValue(AppName) != null;
            }
        }

        private void ToggleStartup_Click(object sender, RoutedEventArgs e)
        {
            var menuItem = sender as System.Windows.Controls.MenuItem;
            if (menuItem != null)
            {
                bool enable = menuItem.IsChecked;
                SetStartup(enable);
                ViewModel.IsStartupEnabled = enable;
            }
        }


        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var helper = new WindowInteropHelper(this);
            var handle = helper.Handle;

            HwndSource.FromHwnd(handle).AddHook(HwndMessageHook);

            var exStyle = (int)WindowStylesInterop.GetWindowLong(handle, (int)WindowStylesInterop.GetWindowLongFields.GWL_EXSTYLE);
            exStyle |= (int)WindowStylesInterop.ExtendedWindowStyles.WS_EX_TOOLWINDOW;
            WindowStylesInterop.SetWindowLong(handle, (int)WindowStylesInterop.GetWindowLongFields.GWL_EXSTYLE, (IntPtr)exStyle);
        }

        private void MainWindow_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }

        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (Left < SystemParameters.VirtualScreenLeft)
                Left = SystemParameters.VirtualScreenLeft;

            if (Left > SystemParameters.VirtualScreenWidth - Width)
                Left = SystemParameters.VirtualScreenWidth - Width;

            if (Top < SystemParameters.VirtualScreenTop)
                Top = SystemParameters.VirtualScreenTop;

            if (Top > SystemParameters.VirtualScreenHeight - Height)
                Top = SystemParameters.VirtualScreenHeight - Height;

            Clock.Properties.Settings.Default.Save();
        }

        private IntPtr HwndMessageHook(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam, ref bool bHandled)
        {
            const int WM_SIZING = 0x0214;
            const int WM_MOVING = 0x0216;

            switch (msg)
            {
                case WM_SIZING:
                case WM_MOVING:
                    {
                        var rect = (WIN32Rectangle)Marshal.PtrToStructure(lParam, typeof(WIN32Rectangle));
                        var dpi = VisualTreeHelper.GetDpi(this);

                        var width = (int)(Width * dpi.DpiScaleX);
                        var minLeft = (int)(SystemParameters.VirtualScreenLeft * dpi.DpiScaleX);
                        var maxLeft = (int)(SystemParameters.VirtualScreenWidth * dpi.DpiScaleX - width);

                        var height = (int)(Height * dpi.DpiScaleY);
                        var minTop = (int)(SystemParameters.VirtualScreenTop * dpi.DpiScaleY);
                        var maxTop = (int)(SystemParameters.VirtualScreenHeight * dpi.DpiScaleY - height);

                        if (rect.Left < minLeft)
                        {
                            rect.Left = minLeft;
                            bHandled = true;
                        }

                        if (rect.Left > maxLeft)
                        {
                            rect.Left = maxLeft;
                            bHandled = true;
                        }

                        if (rect.Top < minTop)
                        {
                            rect.Top = minTop;
                            bHandled = true;
                        }

                        if (rect.Top > maxTop)
                        {
                            rect.Top = maxTop;
                            bHandled = true;
                        }

                        if (bHandled)
                        {
                            rect.Right = rect.Left + width;
                            rect.Bottom = rect.Top + height;
                            Marshal.StructureToPtr(rect, lParam, true);
                        }
                    }
                    break;

                default:
                    break;
            }
            return IntPtr.Zero;
        }

        private void QuitCommandOnExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            System.Windows.Application.Current.Shutdown();
        }

        private void ToggleTopmostOnExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            Properties.Settings.Default.Topmost = !Properties.Settings.Default.Topmost;
            Clock.Properties.Settings.Default.Save();
        }

        private void ChangeFontSizeOnExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            if (e.Parameter is double newSize)
            {
                Properties.Settings.Default.TimeFontSize = newSize.ToString();
                Properties.Settings.Default.Save();
            }
        }

        private void ChangeFontColorOnExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            var colorPickerWindow = new ColorPickerWindow();
            SetColorPickerWindowPosition(colorPickerWindow);
            if (colorPickerWindow.ShowDialog() == true)
            {
                var color = colorPickerWindow.SelectedColor;
                if (color.HasValue)
                {
                    var brush = new SolidColorBrush(color.Value);
                    Properties.Settings.Default.TimeColor = new BrushConverter().ConvertToString(brush);
                    Properties.Settings.Default.Save();
                }
            }
        }

        private void SetColorPickerWindowPosition(Window colorPickerWindow)
        {
            // Get the position of the main window
            var mainWindowRect = new Rect(Left, Top, Width, Height);

            // Get the screen containing the main window
            var screen = Screen.FromRectangle(new System.Drawing.Rectangle((int)mainWindowRect.Left, (int)mainWindowRect.Top, (int)mainWindowRect.Width, (int)mainWindowRect.Height));
            var screenBounds = screen.WorkingArea;

            // Calculate the position for the color picker window
            double left = mainWindowRect.Right;
            double top = mainWindowRect.Top;

            // Adjust the position if the color picker window would be off-screen
            if (left + colorPickerWindow.Width > screenBounds.Right)
            {
                left = mainWindowRect.Left - colorPickerWindow.Width;
            }
            if (top + colorPickerWindow.Height > screenBounds.Bottom)
            {
                top = mainWindowRect.Bottom - colorPickerWindow.Height;
            }
            if (left < screenBounds.Left)
            {
                left = screenBounds.Left;
            }
            if (top < screenBounds.Top)
            {
                top = screenBounds.Top;
            }

            // Set the position of the color picker window
            colorPickerWindow.Left = left;
            colorPickerWindow.Top = top;
        }

        private void TaskbarIcon_TrayLeftMouseDown(object sender, RoutedEventArgs e)
        {
            Activate();
        }

        private void TaskbarIcon_TrayRightMouseDown(object sender, RoutedEventArgs e)
        {
            ContextMenu.IsOpen = true;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
