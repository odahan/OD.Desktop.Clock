using System;
using System.Globalization;

namespace Clock
{
    /// <summary>
    /// Formats the date and time shown by the clock. Some cultures abbreviate
    /// the day and month names with a trailing dot ("mar.", "déc.") or with
    /// more than three letters ("juil.", "sept."); the short-name option is
    /// meant to use three letters, so the abbreviations are shortened here.
    /// The same method is used to measure the frozen clock width, so the width
    /// always matches the text that is actually displayed.
    /// </summary>
    internal static class ClockTextFormatter
    {
        public static string Format(DateTime value, string format, CultureInfo culture)
        {
            if (string.IsNullOrWhiteSpace(format))
                format = "F";

            string text;

            try
            {
                text = value.ToString(format, culture);
            }
            catch (FormatException)
            {
                // A hand-edited settings file must not stop the clock.
                text = value.ToString("F", culture);
                format = "F";
            }

            if (UsesShortNames(format))
                text = ShortenAbbreviations(text, culture);

            return text;
        }

        private static bool UsesShortNames(string format)
        {
            return format.IndexOf("ddd", StringComparison.Ordinal) >= 0 ||
                   format.IndexOf("MMM", StringComparison.Ordinal) >= 0;
        }

        private static string ShortenAbbreviations(string text, CultureInfo culture)
        {
            foreach (string name in culture.DateTimeFormat.AbbreviatedDayNames)
                text = ReplaceAbbreviation(text, name);

            foreach (string name in culture.DateTimeFormat.AbbreviatedMonthNames)
                text = ReplaceAbbreviation(text, name);

            return text;
        }

        private static string ReplaceAbbreviation(string text, string name)
        {
            if (string.IsNullOrEmpty(name))
                return text;

            string shortName = name.TrimEnd('.');
            if (shortName.Length > 3)
                shortName = shortName.Substring(0, 3);

            return shortName == name
                ? text
                : text.Replace(name, shortName, StringComparison.CurrentCulture);
        }
    }
}
