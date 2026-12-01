using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace Clock
{
    public partial class App : Application
    {
        private const string MutexName = @"Local\ClockAppENAXOS";
        private const string ShowEventName = @"Local\ClockAppENAXOS.Show";

        private static Mutex _mutex;
        private static EventWaitHandle _showEvent;
        private bool _isFirstInstance;

        public App()
        {
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            Exit += Application_Exit;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            bool createdNew;
            _mutex = new Mutex(true, MutexName, out createdNew);

            if (!createdNew)
            {
                // The mutex can be left abandoned by a crashed instance: try to
                // take ownership before deciding that another clock is running.
                bool ownsMutex = false;
                try
                {
                    ownsMutex = _mutex.WaitOne(0);
                }
                catch (AbandonedMutexException)
                {
                    ownsMutex = true;
                }

                if (!ownsMutex)
                {
                    // Another instance owns the clock: ask it to come to the front.
                    try
                    {
                        using (EventWaitHandle showEvent = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            showEvent.Set();
                        }
                    }
                    catch
                    {
                    }

                    Shutdown();
                    return;
                }
            }

            _isFirstInstance = true;
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);

            var listener = new Thread(ListenForShowRequests)
            {
                IsBackground = true,
                Name = "Clock.ShowListener"
            };
            listener.Start();

            // Migrate user settings from a previous version's config folder.
            try
            {
                string currentVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
                if (Clock.Properties.Settings.Default.SettingsVersion != currentVersion)
                {
                    try
                    {
                        Clock.Properties.Settings.Default.Upgrade();
                    }
                    catch
                    {
                    }

                    Clock.Properties.Settings.Default.SettingsVersion = currentVersion;
                    Clock.Properties.Settings.Default.Save();
                }
            }
            catch
            {
            }

            base.OnStartup(e);
        }

        private void ListenForShowRequests()
        {
            while (true)
            {
                _showEvent.WaitOne();

                try
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (MainWindow is Clock.MainWindow window)
                            window.ShowAndActivate();
                    }));
                }
                catch
                {
                }
            }
        }

        private void Application_Exit(object sender, ExitEventArgs e)
        {
            // Only the real instance owns the settings file.
            if (_isFirstInstance)
                Clock.Properties.Settings.Default.Save();
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            LogException(e.Exception);
            e.Handled = true;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            LogException(e.ExceptionObject as Exception);
        }

        private static void LogException(Exception exception)
        {
            if (exception == null)
                return;

            try
            {
                string directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Clock",
                    "logs");
                Directory.CreateDirectory(directory);

                string file = Path.Combine(directory, $"error-{DateTime.Now:yyyyMMdd}.log");
                File.AppendAllText(file, $"[{DateTime.Now:O}] {exception}{Environment.NewLine}{Environment.NewLine}");
            }
            catch
            {
            }
        }
    }
}
