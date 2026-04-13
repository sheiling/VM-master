using System.Windows;
using VM.Start.Core;

namespace Plugin.Morphology
{
    /// <summary>
    /// BinaryView.xaml 的交互逻辑
    /// </summary>
    public partial class Morphology : ModuleViewBase
    {
        public Morphology()
        {
            InitializeComponent();
        }
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();

        }
    }
}
