using MahApps.Metro.Controls;
using System.Windows;

namespace Plugin.Matching
{
    /// <summary>
    /// EditView.xaml 的交互逻辑
    /// </summary>
    public partial class EditView : MetroWindow
    {
        public EditView()
        {
            InitializeComponent();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
