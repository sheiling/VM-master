using System.Windows;
using VM.Start.Core;

namespace Plugin.Receive
{
    /// <summary>
    /// ReceiveStrView.xaml 的交互逻辑
    /// </summary>
    public partial class ReceiveView : ModuleViewBase
    {
        public ReceiveView()
        {
            InitializeComponent();
        }
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

    }
}
