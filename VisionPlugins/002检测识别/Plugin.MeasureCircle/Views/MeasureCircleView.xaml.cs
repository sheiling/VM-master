using System.Windows;
using VM.Start.Core;

namespace Plugin.MeasureCircle
{
    /// <summary>
    /// MeasureCircleView.xaml 的交互逻辑
    /// </summary>
    public partial class MeasureCircleView : ModuleViewBase
    {
        public MeasureCircleView()
        {
            InitializeComponent();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
