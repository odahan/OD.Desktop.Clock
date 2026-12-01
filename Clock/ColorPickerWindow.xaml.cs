using System.Windows;
using System.Windows.Media;

namespace Clock
{
    /// <summary>
    /// Interaction logic for ColorPickerWindow.xaml
    /// </summary>
    public partial class ColorPickerWindow : Window
    {
        public ColorPickerWindow()
        {
            InitializeComponent();
        }

        public Color? SelectedColor { get; private set; }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            SelectedColor = colorPicker.SelectedColor;
            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
