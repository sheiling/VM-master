using Newtonsoft.Json;
using System.ComponentModel;
using System.Windows;
using VisionDesigner;
using VisionDesigner.ColorConvert;
using VM.Common.Enums;
using VM.Common.EventMgrLib;
using VM.Common.Helper;
using VM.Dialogs.Views;
using VM.Start.Attributes;
using VM.Start.Common;
using VM.Start.Core;
using VM.Start.Events;
using VM.Start.ViewModels;




namespace Plugin.ColorConvert
{

    #region enum
    public enum eLinkCommand
    {
        InputImageLink,
        PositionFix
    }

    #endregion

    [Category("颜色处理")]
    [DisplayName("颜色转换")]
    [ModuleImageName("ColorConvert")]
    [JsonObject(MemberSerialization.OptOut)]
    public class MorViewModel : ModuleBase
    {
        #region  属性
        private CColorConvertTool _color_Toolobj = null;
        private CColorConvertTool color_Toolobj
        {
            get
            {
                try
                {
                    if (_color_Toolobj == null)
                    {
                        _color_Toolobj = new CColorConvertTool();
                    }
                }
                catch (MvdException ex)
                {
                    if (ex.ErrorCode == MVD_ERROR_CODE.MVD_E_RUNTIME)
                    {
                        MessageView.Ins.MessageBoxShow("运行环境异常，请停止项目并检查加密狗！", eMsgType.Error);
                    }
                    else
                    {
                        MessageView.Ins.MessageBoxShow("创建实例失败！", eMsgType.Error);
                    }
                }
                return _color_Toolobj;
            }

        }

        private CMvdImage m_stColor = new CMvdImage();
        /// <summary>
        /// 参数
        /// </summary>
        private ParamModel _Param;
        public ParamModel Param
        {
            get
            {
                if (_Param == null)
                {
                    _Param = new ParamModel();
                }
                return _Param;
            }
            set
            {
                Set(ref _Param, value);
            }
        }
        #endregion
        #region  数据接口



        private Array _OutImgTypes = Enum.GetValues(typeof(OutImageTypes));
        public Array OutImgTypes
        {
            get { return _OutImgTypes; }
            set { Set(ref _OutImgTypes, value); }
        }

        private OutImageTypes _OutImgType = OutImageTypes.颜色转换图像;
        public OutImageTypes OutImgType
        {
            get { return _OutImgType; }
            set
            {
                Set(ref _OutImgType, value);
                UpdateOutImage();
            }
        }

        /// <summary>
        /// ROI
        /// </summary>
        public CMvdShape ROI;
        private ROITypeEnum _ROIType = ROITypeEnum.全图;
        public ROITypeEnum ROIType
        {
            get { return _ROIType; }
            set
            {
                Set(ref _ROIType, value, new Action(() =>
                {
                    mWindowH.ROI = ROI;
                    switch (_ROIType)
                    {
                        case ROITypeEnum.全图:
                            mWindowH.ROIType = ROITypeEnum.全图;
                            break;
                        case ROITypeEnum.矩形:
                            mWindowH.ROIType = ROITypeEnum.矩形;
                            break;
                        default:
                            break;
                    }
                }));
            }
        }

        #endregion
        #region 指令
        [Newtonsoft.Json.JsonIgnore]
        private CommandBase _LinkCommand;
        [Newtonsoft.Json.JsonIgnore]
        public CommandBase LinkCommand
        {
            get
            {
                if (_LinkCommand == null)
                {
                    //以GUID+类名作为筛选器
                    EventMgr.Ins.GetEvent<VarChangedEvent>().Subscribe(OnVarChanged, o => o.SendName.StartsWith($"{ModuleGuid}"));
                    _LinkCommand = new CommandBase((obj) =>
                    {
                        eLinkCommand linkCommand = (eLinkCommand)obj;
                        switch (linkCommand)
                        {
                            case eLinkCommand.InputImageLink:
                                CommonMethods.GetModuleList(ModuleParam, VarLinkViewModel.Ins.Modules, "Image");
                                EventMgr.Ins.GetEvent<OpenVarLinkViewEvent>().Publish($"{ModuleGuid},InputImageLink");
                                break;
                            case eLinkCommand.PositionFix:
                                CommonMethods.GetModuleList(ModuleParam, VarLinkViewModel.Ins.Modules, "CPositionFixTool");
                                EventMgr.Ins.GetEvent<OpenVarLinkViewEvent>().Publish($"{ModuleGuid},PositionFix");
                                break;
                            default:
                                break;
                        }
                    });
                }
                return _LinkCommand;
            }
        }

        [Newtonsoft.Json.JsonIgnore]
        private CommandBase _ExecuteCommand;
        [Newtonsoft.Json.JsonIgnore]
        public CommandBase ExecuteCommand
        {
            get
            {
                if (_ExecuteCommand == null)
                {
                    _ExecuteCommand = new CommandBase((obj) =>
                    {
                        ExeModule();
                    });
                }
                return _ExecuteCommand;
            }
        }

        [Newtonsoft.Json.JsonIgnore]
        private CommandBase _ConfirmCommand;
        [Newtonsoft.Json.JsonIgnore]
        public CommandBase ConfirmCommand
        {
            get
            {
                if (_ConfirmCommand == null)
                {
                    _ConfirmCommand = new CommandBase((obj) =>
                    {
                        var view = this.ModuleView as ColorConvert;
                        if (view != null)
                        {
                            view.Close();
                        }
                    });
                }
                return _ConfirmCommand;
            }
        }
        #endregion
        #region 方法
        public override void Loaded()
        {
            base.Loaded();
            var view = ModuleView as ColorConvert;
            if (view != null)
            {
                ClosedView = true;
                if (DispImage == null)
                {
                    SetDefaultLink();
                    if (InputImageLinkText == null) return;
                }
                GetDispImage(InputImageLinkText);
            }
        }

        public override void SetDefaultLink()
        {
            if (InputImageLinkText == null)
            {
                CommonMethods.GetModuleList(ModuleParam, VarLinkViewModel.Ins.Modules, "Image");
                var moduls = VarLinkViewModel.Ins.Modules.LastOrDefault();
                if (moduls?.VarModels.Count > 0)
                {
                    InputImageLinkText = $"&{moduls.DisplayName}.{moduls.VarModels[0].Name}";
                }
            }

            if (PositionFixText == null)
            {
                CommonMethods.GetModuleList(ModuleParam, VarLinkViewModel.Ins.Modules, "CPositionFixTool");
                var moduls = VarLinkViewModel.Ins.Modules.LastOrDefault();
                if (moduls?.VarModels.Count > 0)
                {
                    PositionFixText = $"&{moduls.DisplayName}.{moduls.VarModels[0].Name}";
                }
            }
        }

        private void OnVarChanged(VarChangedEventParamModel obj)
        {
            switch (obj.SendName.Split(',')[1])
            {
                case "InputImageLink":
                    InputImageLinkText = obj.LinkName;
                    if (InputImageLinkText == null) return;
                    GetDispImage(InputImageLinkText);
                    break;
                case "PositionFix":
                    PositionFixText = obj.LinkName;
                    if (PositionFixText == null) return;
                    GetPositionFix(PositionFixText);
                    break;
                default:
                    break;
            }
        }

        public override bool ExeModule()
        {
            try
            {
                Stopwatch.Restart();
                Application.Current.Dispatcher.Invoke(() =>
                {
                    mWindowH.Clear();
                    if (InputImageLinkText != null)
                    {
                        GetDispImage(InputImageLinkText);
                    }
                    else
                    {
                        SetDefaultLink();
                    }
                });

                if (null == color_Toolobj || (DispImage == null))
                {
                    ChangeModuleRunStatus(eRunStatus.NG);
                    return false;
                }
                color_Toolobj.InputImage = DispImage;
                //判断ROI 将roi赋值给需要二值化的图片
                if (IsPositionFix && PositionFixTool != null && mWindowH.ROI != null)
                {
                    PositionFixTool.BasicParam.InitialShape = mWindowH.ROI;
                    PositionFixTool.Run();
                    mWindowH.PositionFixROI = PositionFixTool.Result.CorrectedShape;
                    color_Toolobj.ROI = mWindowH.PositionFixROI;
                }
                else
                {
                    color_Toolobj.ROI = mWindowH.ROI;
                }
                ROI = mWindowH.ROI;

                Param.Morupdata(color_Toolobj);
                color_Toolobj.Run();


                if (Param.ColorConverType != "RGB转灰度")
                {
                    if (color_Toolobj.Result != null)
                    {

                        CMvdImage stOutputImage = color_Toolobj.Result.OutputImage;
                        MVD_IMAGE_DATA_INFO stImageDataInfo = new MVD_IMAGE_DATA_INFO();
                        switch (Param.ChannelType)
                        {
                            case "第一通道":
                                stImageDataInfo.stDataChannel[0].nSize = stOutputImage.GetImageData(0).nSize;
                                stImageDataInfo.stDataChannel[0].nLen = stOutputImage.GetImageData(0).nLen;
                                stImageDataInfo.stDataChannel[0].nRowStep = stOutputImage.GetImageData(0).nRowStep;
                                stImageDataInfo.stDataChannel[0].arrDataBytes = stOutputImage.GetImageData(0).arrDataBytes;
                                m_stColor.InitImage(stOutputImage.Width, stOutputImage.Height, MVD_PIXEL_FORMAT.MVD_PIXEL_MONO_08, stImageDataInfo);
                                break;
                            case "第二通道":
                                stImageDataInfo.stDataChannel[0].nSize = stOutputImage.GetImageData(1).nSize;
                                stImageDataInfo.stDataChannel[0].nLen = stOutputImage.GetImageData(1).nLen;
                                stImageDataInfo.stDataChannel[0].nRowStep = stOutputImage.GetImageData(1).nRowStep;
                                stImageDataInfo.stDataChannel[0].arrDataBytes = stOutputImage.GetImageData(1).arrDataBytes;
                                m_stColor.InitImage(stOutputImage.Width, stOutputImage.Height, MVD_PIXEL_FORMAT.MVD_PIXEL_MONO_08, stImageDataInfo);
                                break;
                            case "第三通道":
                                stImageDataInfo.stDataChannel[0].nSize = stOutputImage.GetImageData(2).nSize;
                                stImageDataInfo.stDataChannel[0].nLen = stOutputImage.GetImageData(2).nLen;
                                stImageDataInfo.stDataChannel[0].nRowStep = stOutputImage.GetImageData(2).nRowStep;
                                stImageDataInfo.stDataChannel[0].arrDataBytes = stOutputImage.GetImageData(2).arrDataBytes;
                                m_stColor.InitImage(stOutputImage.Width, stOutputImage.Height, MVD_PIXEL_FORMAT.MVD_PIXEL_MONO_08, stImageDataInfo);
                                break;


                        }
                    }

                }
                else
                {
                    m_stColor = color_Toolobj.Result.OutputImage;
                }


                Application.Current.Dispatcher.Invoke(() =>
                {
                    UpdateOutImage();
                });

                ChangeModuleRunStatus(eRunStatus.OK);
                return true;
            }
            catch
            {
                ChangeModuleRunStatus(eRunStatus.NG);
                return false;
            }
        }

        public override bool ExeModule(string TemplateName)
        {
            return ExeModule();
        }

        public override void AddOutputParams()
        {
            base.AddOutputParams();

            AddOutputParam("颜色转换图像", "Image", m_stColor);
        }

        private void UpdateOutImage()
        {
            try
            {
                switch (OutImgType)
                {
                    case OutImageTypes.原图:
                        mWindowH.Image = DispImage;
                        //mWindowH.DrawRectangleFList(m_lBlobBoxRender1);
                        break;
                    case OutImageTypes.颜色转换图像:
                        if (m_stColor != null)
                        {
                            mWindowH.Image = m_stColor;
                        }
                        break;

                    default:
                        break;
                }
            }
            catch
            {

            }
        }

        #endregion
    }
}
