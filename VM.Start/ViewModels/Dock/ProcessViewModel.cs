using VM.Common.Helper;

namespace VM.Start.ViewModels.Dock
{
    public class ProcessViewModel : NotifyPropertyBase
    {
        #region Singleton
        private static readonly ProcessViewModel _instance = new ProcessViewModel();

        private ProcessViewModel()
        {
        }
        public static ProcessViewModel Ins
        {
            get { return _instance; }
        }
        #endregion


    }
}
