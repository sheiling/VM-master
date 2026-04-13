using System.Windows;
using VM.Start.Core;

namespace Plugin.Binary
{
    /// <summary>
    /// BinaryView.xaml 的交互逻辑
    /// </summary>
    public partial class BinaryView : ModuleViewBase
    {
        public BinaryView()
        {
            InitializeComponent();
        }
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();

        }
    }
}
