using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Threading;

namespace Clock
{
    public class ClockViewModel : INotifyPropertyChanged
    {
        private string _timeText;
        private bool _isStartupEnabled;

        public event PropertyChangedEventHandler PropertyChanged;

        public string TimeText
        {
            get { return _timeText; }
            private set
            {
                if (_timeText == value)
                    return;

                _timeText = value;
                OnPropertyChanged(nameof(TimeText));
            }
        }

        public bool IsStartupEnabled
        {
            get { return _isStartupEnabled; }
            set
            {
                if (_isStartupEnabled == value)
                    return;

                _isStartupEnabled = value;
                OnPropertyChanged(nameof(IsStartupEnabled));
            }
        }

        public ClockViewModel()
        {
            Timer.Tick += OnTimer;
            UpdateTime();

            Timer.Interval = TimeSpan.FromMilliseconds(1000 - DateTime.Now.Millisecond + 5);
            Timer.Start();
        }

        /// <summary>
        /// Re-applies the current date/time format without waiting for the next tick.
        /// </summary>
        public void Refresh()
        {
            UpdateTime();
        }

        private void OnTimer(object sender, EventArgs e)
        {
            UpdateTime();

            // Re-align on the next second instead of accumulating drift.
            Timer.Interval = TimeSpan.FromMilliseconds(1000 - DateTime.Now.Millisecond + 5);
        }

        private void UpdateTime()
        {
            TimeText = ClockTextFormatter.Format(DateTime.Now, DateFormat, CultureInfo.CurrentCulture);
        }

        private static string DateFormat
        {
            get
            {
                string format = Properties.Settings.Default.DateFormat;
                return string.IsNullOrWhiteSpace(format) ? "F" : format;
            }
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private DispatcherTimer Timer { get; } = new DispatcherTimer();
    }
}
