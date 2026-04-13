
using Newtonsoft.Json;
using System.IO;
using VisionDesigner;
using VM.Common.Enums;
using VM.Common.EventMgrLib;
using VM.Common.Helper;
using VM.Controls;
using VM.Events;
using VM.Models;

namespace VM.Core
{
    public delegate void ImageGrabcallback(CMvdImage img);
    [JsonObject(MemberSerialization.OptOut)]
    public class CameraBase : NotifyPropertyBase, IDisposable
    {
        #region 属性
        /// <summary>采集图像 </summary>
        [Newtonsoft.Json.JsonIgnore]
        public CMvdImage Image = new CMvdImage();
        /// <summary>采集信号 </summary>
        [Newtonsoft.Json.JsonIgnore]
        public AutoResetEvent EventWait = new AutoResetEvent(false);
        /// <summary>软触发时收到图像信号-同步</summary>
        [Newtonsoft.Json.JsonIgnore]
        public AutoResetEvent SignalWait = new AutoResetEvent(false);
        /// <summary>软触发时收到图像信号-异步</summary>
        [Newtonsoft.Json.JsonIgnore]
        public AutoResetEvent GetSignalWait = new AutoResetEvent(false);
        /// <summary>扩展信息 </summary>
        [Newtonsoft.Json.JsonIgnore]
        public object ExtInfo;
        /// <summary>触发模式列表</summary>
        public Array TrigModes { get; set; } = Enum.GetValues(typeof(eTrigMode));

        private eTrigMode _TrigMode;
        /// <summary>触发模式</summary>
        public eTrigMode TrigMode
        {
            get => _TrigMode;
            set => Set(ref _TrigMode, value);
        }

        /// <summary>最新编号 </summary>
        [Newtonsoft.Json.JsonIgnore]
        public static int LastNo = 0;
        private string _CameraNo;
        /// <summary>设备自己编号 </summary>
        [Newtonsoft.Json.JsonIgnore]
        public string CameraNo
        {
            get { return _CameraNo; }
            set { _CameraNo = value; RaisePropertyChanged(); }
        }
        /// <summary>设备内部编号</summary>
        [Newtonsoft.Json.JsonIgnore]
        public string SerialNo { set; get; }
        /// <summary>相机类型</summary>
        [Newtonsoft.Json.JsonIgnore]
        public string CameraType { set; get; }
        /// <summary>备注</summary>
        [Newtonsoft.Json.JsonIgnore]
        public string Remarks { get; set; }
        /// <summary>初始连接状态</summary>
        [Newtonsoft.Json.JsonIgnore]
        private bool _Connected = false;
        [Newtonsoft.Json.JsonIgnore]
        public bool Connected
        {
            get { return _Connected; }
            set
            {
                _bConnect = value;
                Set(ref _Connected, value);
                //Set(ref _Connected, value, new Action(() => EventMgr.Ins.GetEvent<HardwareChangedEvent>().Publish())); 
            }
        }

        public static volatile bool _bConnect = false;
        public static volatile bool _bExit = false;


        /// <summary>设备内部IP</summary>
        [Newtonsoft.Json.JsonIgnore]
        private string _CameraIP;
        public string CameraIP
        {
            get => _CameraIP;
            set => Set(ref _CameraIP, value);
        }
        /// <summary>最大高度</summary>
        [Newtonsoft.Json.JsonIgnore]
        public int WidthMax { set; get; } = 0;
        /// <summary>最大高度 </summary>
        [Newtonsoft.Json.JsonIgnore]
        public int HeightMax { set; get; } = 0;
        /// <summary>曝光 </summary>
        [Newtonsoft.Json.JsonIgnore]
        private float _ExposeTime = 50000;
        public float ExposeTime
        {
            get { return _ExposeTime; }
            set
            {
                _ExposeTime = value; RaisePropertyChanged();
                SetSetting();
            }
        }
        /// <summary>增益</summary>
        private float _Gain = 5;
        [Newtonsoft.Json.JsonIgnore]
        public float Gain
        {
            get => _Gain;
            set
            {
                Set(ref _Gain, value);
                SetSetting();
            }

        }
        /// <summary>帧率</summary>
        private float _FrameRate = 20;

        [Newtonsoft.Json.JsonIgnore]
        public float FrameRate
        {
            get => _FrameRate;
            set => Set(ref _FrameRate, value);
        }
        [Newtonsoft.Json.JsonIgnore]
        public float ExposeTimeMax { set; get; } = 0;
        [Newtonsoft.Json.JsonIgnore]
        public float ExposeTimeMin { set; get; } = 0;
        /// <summary>宽度</summary>
        [Newtonsoft.Json.JsonIgnore]
        private uint _Width;
        public uint Width
        {
            get => _Width;
            set => Set(ref _Width, value);
        }
        /// <summary>高度</summary>
        [Newtonsoft.Json.JsonIgnore]
        public uint _Height;
        public uint Height
        {
            get => _Height;
            set => Set(ref _Height, value);
        }
        [Newtonsoft.Json.JsonIgnore]
        public float GainMax { set; get; } = 0;
        [Newtonsoft.Json.JsonIgnore]
        public float GainMin { set; get; } = 0;
        /// <summary>帧率 </summary>
        [Newtonsoft.Json.JsonIgnore]
        public string Framerate { set; get; } = "0";


        public readonly object _Imagelock = new();

        public IImageProcessor _imageProcessor;   // 图像处理器
        public IImageProcessor ImageProcessor
        {
            get => _imageProcessor;
            set
            {
                if (_imageProcessor != value)
                {
                    //  _imageProcessor._displayControl.MVDRender.ClearImages();
                    _imageProcessor._displayControl.MVDRender.ClearShapes();
                    _imageProcessor._displayControl.AddedShapes.Clear();
                    _imageProcessor._displayControl._addedShapes.Clear();
                    _imageProcessor.UnbindEvents();
                    _imageProcessor = value ?? throw new ArgumentNullException(nameof(ImageProcessor));
                    _imageProcessor?.BindEvents();
                }

            }
        }
        #endregion
        #region 构造函数
        /// <summary> 创建相机实体</summary>
        public CameraBase()
        {
            EventMgr.Ins.GetEvent<SoftwareExitEvent>().Subscribe(DisConnectDev);
        }
        public CameraBase(string _SerialNo)
        {
            LastNo++;
            CameraNo = "Dev" + LastNo;
        }
        #endregion
        #region 虚函数
        /// <summary> 搜索相机</summary>    
        public virtual List<CameraInfoModel> SearchCameras() { return null; }
        /// <summary> 建立连接</summary>
        public virtual void ConnectDev()
        {
            string filePath = FilePaths.ConfigFilePath + "CameraConfig";
            if (!Directory.Exists(filePath))
            {
                Directory.CreateDirectory(filePath);
            }
            LoadSetting(filePath + this.SerialNo);
            EventMgr.Ins.GetEvent<HardwareChangedEvent>().Publish();
        }
        /// <summary> 断开连接</summary>
        public virtual void DisConnectDev()
        {
            EventMgr.Ins.GetEvent<HardwareChangedEvent>().Publish();
        }
        public virtual IPConfig GetIpConfig() { return new IPConfig(); }
        public virtual void SetIpConfig(IPConfig iPConfig) { }
        public virtual void SetGain(float value) { }
        public virtual void SetWidth(int value) { }
        public virtual void SetHeight(float value) { }
        public virtual void SetExposureTime(float value) { }
        public virtual void SetFrameRate(float value) { }
        /// <summary>抓捕图像</summary>
        /// <param name="byHand">是否手动采图</param>
        public virtual bool CaptureSingleImage() { return true; }
        public virtual bool CaptureContinualImage(bool flag) { return true; }
        public virtual bool SetOutPut(int index, int time) { return true; }
        /// <summary> 导出设置</summary>
        public virtual void SaveSetting(string filePath) { }
        /// <summary> 导入设置</summary>
        public virtual void LoadSetting(string filePath) { }
        /// <summary> 获取相机参数</summary>
        public virtual void GetParams() { }
        /// <summary> 相机设置</summary>
        public virtual void SetSetting() { }
        /// <summary>设置触发模式 </summary>
        public virtual bool SetTriggerMode(eTrigMode mode)
        {
            return true;
        }
        /// <summary>参数设置</summary>
        public virtual void CameraChanged(ChangType changTyp) { }

        public bool disposedValue;// 确保只销毁一次资源
        public virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    // 释放托管资源
                    EventWait?.Dispose();          // 释放 AutoResetEvent 资源
                    SignalWait?.Dispose();         // 释放 AutoResetEvent 资源
                    GetSignalWait?.Dispose();      // 释放 AutoResetEvent 资源
                }

                // TODO: 释放未托管的资源(未托管的对象)并重写终结器
                // TODO: 将大型字段设置为 null
                disposedValue = true;
            }
        }

        // // TODO: 仅当“Dispose(bool disposing)”拥有用于释放未托管资源的代码时才替代终结器
        ~CameraBase()
        {
            // 不要更改此代码。请将清理代码放入“Dispose(bool disposing)”方法中
            Dispose(disposing: false);
        }

        public void Dispose()
        {
            // 不要更改此代码。请将清理代码放入“Dispose(bool disposing)”方法中
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
        #endregion
    }

    public class IPConfig
    {
        public string IpRange;
        public string CurrentIP;
        public string SubnetMask;
        public string DefaultGateway;
    }

    public interface IImageProcessor
    {
        /// <summary>
        /// 用于显示图像的控件
        /// </summary>
        DisplayControl _displayControl { get; }
        /// <summary>
        /// 预处理
        /// </summary>
        void ProProcess();
        /// <summary>
        /// 处理图像数据
        /// </summary>
        /// <param name="image">输入图像数据</param>
        /// <returns>处理后的图像数据</returns>
        void ProcessImage(CMvdImage image);
        /// <summary>
        /// 绑定事件
        /// </summary>
        void BindEvents();
        /// <summary>
        /// 解除绑定
        /// </summary>
        void UnbindEvents();
    }

}
