using VM.Common.Helper;

namespace Plugin.Defect
{
    [Serializable]
    public class ResultTemplateMatch : NotifyPropertyBase
    {
        /// <summary>
        /// ID
        /// </summary>
        /// 
        private double _ID;
        public double ID
        {
            get { return _ID; }
            set { Set(ref _ID, value); }
        }
        private double _Width;
        public double Width
        {
            get { return _Width; }
            set { Set(ref _Width, value); }
        }

        /// <summary>
        /// 匹配分数
        /// </summary>
        private double _Height;
        public double Height
        {
            get { return _Height; }
            set { Set(ref _Height, value); }
        }

        /// <summary>
        /// X坐标
        /// </summary>
        private double _X;
        public double X
        {
            get { return _X; }
            set { Set(ref _X, value); }
        }

        /// <summary>
        /// Y坐标
        /// </summary>
        private double _Y;
        public double Y
        {
            get { return _Y; }
            set { Set(ref _Y, value); }
        }

        /// <summary>
        /// 角度
        /// </summary>
        private double _Angle;
        public double Angle
        {
            get { return _Angle; }
            set { Set(ref _Angle, value); }
        }

    }
}
