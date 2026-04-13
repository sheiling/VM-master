using MahApps.Metro.Controls;
using System.Windows;

namespace Plugin.Defect
{
    /// <summary>
    /// EditView.xaml 的交互逻辑
    /// </summary>
    public partial class DefectEditView : MetroWindow
    {
        public DefectEditView()
        {
            InitializeComponent();

        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
