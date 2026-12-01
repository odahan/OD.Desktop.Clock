using System.Globalization;
using System.Windows.Controls;

namespace Clock
{
    public class FontSizeValidationRule : ValidationRule
    {
        public const double Minimum = 8;
        public const double Maximum = 400;

        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            string text = value as string;

            double size;
            if (text != null &&
                double.TryParse(text, NumberStyles.Float, cultureInfo, out size) &&
                size >= Minimum &&
                size <= Maximum)
            {
                return ValidationResult.ValidResult;
            }

            return new ValidationResult(false, "Enter a font size between 8 and 400.");
        }
    }
}
