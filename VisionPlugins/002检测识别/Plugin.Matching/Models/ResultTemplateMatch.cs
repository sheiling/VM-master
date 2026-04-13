using VM.Common.Helper;

namespace Plugin.Matching
{
    [Serializable]
    public class ResultTemplateMatch : NotifyPropertyBase
    {
        /// <summary>
        /// ID
        /// </summary>
        private int _ID;
        public int ID
        {
            get { return _ID; }
            set { Set(ref _ID, value); }
        }

        /// <summary>
        /// 匹配分数
        /// </summary>
        private double _Score;
        public double Score
        {
            get { return _Score; }
            set { Set(ref _Score, value); }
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
