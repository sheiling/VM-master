using System.Windows;
using VM.Start.Core;

namespace Plugin.ColorConvert
{
    /// <summary>
    /// BinaryView.xaml 的交互逻辑
    /// </summary>
    public partial class ColorConvert : ModuleViewBase
    {
        public ColorConvert()
        {
            InitializeComponent();
        }
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();

        }
    }
}
