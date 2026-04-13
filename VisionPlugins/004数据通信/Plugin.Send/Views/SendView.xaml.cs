using System.Windows;
using VM.Start.Core;

namespace Plugin.Send
{
    /// <summary>
    /// BinaryView.xaml 的交互逻辑
    /// </summary>
    public partial class SendView : ModuleViewBase
    {
        public SendView()
        {
            InitializeComponent();
        }


        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

    }
}
