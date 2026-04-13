using System.Windows;
using VM.Start.Core;

namespace Plugin.Filter
{
    /// <summary>
    /// BinaryView.xaml 的交互逻辑
    /// </summary>
    public partial class FilterView : ModuleViewBase
    {
        public FilterView()
        {
            InitializeComponent();
        }
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();

        }
    }
}
