using System.Windows;
using VM.Start.Core;

namespace Plugin.Enhance
{
    /// <summary>
    /// BinaryView.xaml 的交互逻辑
    /// </summary>
    public partial class EnhanceView : ModuleViewBase
    {
        public EnhanceView()
        {
            InitializeComponent();
        }
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();

        }
    }
}
