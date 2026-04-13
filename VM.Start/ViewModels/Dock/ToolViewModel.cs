using VM.Common.Helper;

namespace VM.Start.ViewModels.Dock
{
    public class ToolViewModel : NotifyPropertyBase
    {
        #region Singleton
        private static readonly ToolViewModel _instance = new ToolViewModel();

        private ToolViewModel()
        {
        }

        public static ToolViewModel Ins
        {
            get { return _instance; }
        }
        #endregion




    }
}
