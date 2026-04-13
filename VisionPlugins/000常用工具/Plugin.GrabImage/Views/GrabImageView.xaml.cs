using System.Windows;
using VM.Start.Core;

namespace Plugin.GrabImage.Views
{
    /// <summary>
    /// GrabImageView.xaml 的交互逻辑
    /// </summary>
    public partial class GrabImageView : ModuleViewBase
    {
        public GrabImageView()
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
