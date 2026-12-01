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
        private string _customFormat;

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

        /// <summary>
        /// Two-way binding for the Custom format TextBox.
        /// Displays exactly what the user typed. Validation is attempted on
        /// every change and the clock display updates instantly when the
        /// format becomes valid (and falls back to the saved format when
        /// the format is invalid).
        /// </summary>
        public string CustomFormat
        {
            get => _customFormat;
            set
            {
                if (_customFormat == value)
                    return;

                _customFormat = value;
                ApplyCustomFormatOrFallback();
            }
        }

        private void ApplyCustomFormatOrFallback()
        {
            var saved = Properties.Settings.Default.DateFormat;
            var displayFormat = string.IsNullOrWhiteSpace(saved) ? "F" : saved;

            if (!string.IsNullOrWhiteSpace(_customFormat))
            {
                try
                {
                    // Validate by formatting the current time.
                    ClockTextFormatter.Format(DateTime.Now, _customFormat, CultureInfo.CurrentCulture);
                    displayFormat = _customFormat;
                    // Also persist the valid custom format.
                    Properties.Settings.Default.DateFormat = _customFormat;
                    Properties.Settings.Default.Save();
                }
                catch (FormatException)
                {
                    // Invalid — the clock will keep showing with the saved format.
                }
            }

            TimeText = ClockTextFormatter.Format(DateTime.Now, displayFormat, CultureInfo.CurrentCulture);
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
            var format = Properties.Settings.Default.DateFormat;
            if (string.IsNullOrWhiteSpace(format))
                format = "F";
            TimeText = ClockTextFormatter.Format(DateTime.Now, format, CultureInfo.CurrentCulture);
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private DispatcherTimer Timer { get; } = new DispatcherTimer();
    }
}
