using MahApps.Metro.Controls;
using System.Windows;

namespace Plugin.BeadGuide
{
    /// <summary>
    /// BeadGuideEditView.xaml 的交互逻辑
    /// </summary>
    public partial class BeadGuideEditView : MetroWindow
    {
        public BeadGuideEditView()
        {
            InitializeComponent();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
