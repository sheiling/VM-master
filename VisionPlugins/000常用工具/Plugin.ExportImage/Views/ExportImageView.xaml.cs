using System.Windows;
using VM.Start.Core;

namespace Plugin.ExportImage
{
    /// <summary>
    /// ExportImageView.xaml 的交互逻辑
    /// </summary>
    public partial class ExportImageView : ModuleViewBase
    {
        public ExportImageView()
        {
            InitializeComponent();
        }

        #region  指令

        /// <summary>
        /// 取消按钮
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }


        #endregion
    }
}
