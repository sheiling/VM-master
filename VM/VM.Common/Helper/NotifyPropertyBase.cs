using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace VM.Common.Helper
{
    [Serializable]
    public class NotifyPropertyBase : INotifyPropertyChanged
    {
        [field: NonSerializedAttribute()]
        public event PropertyChangedEventHandler PropertyChanged;
        public void RaisePropertyChanged([CallerMemberName] string propName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }
        public void Set<T>(ref T field, T value, Action action = null, [CallerMemberName] string propName = "")
        {
            //if (EqualityComparer<T>.Default.Equals(field, value))
            //    return;

            field = value;
            RaisePropertyChanged(propName);
            action?.Invoke();
        }
    }

}
