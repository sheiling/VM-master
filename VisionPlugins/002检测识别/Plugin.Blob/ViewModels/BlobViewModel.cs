using Newtonsoft.Json;
using System.ComponentModel;
using System.Windows;
using VisionDesigner;
using VisionDesigner.BlobFind;
using VM.Common.Enums;
using VM.Common.EventMgrLib;
using VM.Common.Helper;
using VM.Dialogs.Views;
using VM.Start.Attributes;
using VM.Start.Common;
using VM.Start.Core;
using VM.Start.Events;
using VM.Start.ViewModels;

namespace Plugin.Blob
{

    #region enum
    public enum eLinkCommand
    {
        InputImageLink,
        PositionFix
    }

    #endregion

    [Category("检测识别")]
    [DisplayName("Blob分析")]
    [ModuleImageName("Blob")]
    [JsonObject(MemberSerialization.OptOut)]
    public class BlobViewModel : ModuleBase
    {
        #region  属性
        private CBlobFindTool _stBlobFindToolObj;
        private CBlobFindTool m_stBlobFindToolObj
        {
            get
            {
                try
                {
                    if (_stBlobFindToolObj == null)
                    {
                        _stBlobFindToolObj = new CBlobFindTool();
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
                return _stBlobFindToolObj;
            }
        }

        List<CMvdRectangleF> m_lBlobBoxRender1 = new List<CMvdRectangleF>();
        private CMvdShape m_stBlobOutline = null;
        private CMvdImage m_stBinaryImage = null;
        private CMvdImage m_stBlobImage = null;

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

        private OutImageTypes _OutImgType = OutImageTypes.Blob图像;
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
                        var view = this.ModuleView as BlobView;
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
            var view = ModuleView as BlobView;
            if (view != null)
            {
                ClosedView = true;
                if (DispImage == null)
                {
                    SetDefaultLink();
                    if (InputImageLinkText == null) return;
                }
                GetDispImage(InputImageLinkText, true);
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
                    GetDispImage(InputImageLinkText, true);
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
                        GetDispImage(InputImageLinkText, true);
                    }
                    else
                    {
                        SetDefaultLink();
                    }
                });
                m_lBlobBoxRender1.Clear();
                if (null == m_stBlobFindToolObj || (DispImage == null))
                {
                    ChangeModuleRunStatus(eRunStatus.NG);
                    return false;
                }
                m_stBlobFindToolObj.InputImage = DispImage;
                m_stBlobFindToolObj.BasicParam.ShowBlobImageStatus = true;
                if (IsPositionFix && PositionFixTool != null && mWindowH.ROI != null)
                {
                    PositionFixTool.BasicParam.InitialShape = mWindowH.ROI;
                    PositionFixTool.Run();
                    mWindowH.PositionFixROI = PositionFixTool.Result.CorrectedShape;
                    m_stBlobFindToolObj.ROI = mWindowH.PositionFixROI;
                }
                else
                {
                    m_stBlobFindToolObj.ROI = mWindowH.ROI;
                }
                ROI = mWindowH.ROI;
                m_stBlobFindToolObj.ClearMasks();
                Param.UpdateParam(m_stBlobFindToolObj);
                m_stBlobFindToolObj.Run();

                var BlobOutline = new CMvdPointSetF();
                BlobOutline.BorderColor = new MVD_COLOR(0, 255, 0, 255);
                foreach (var item in m_stBlobFindToolObj.Result.BlobInfo)
                {
                    CMvdRectangleF blobBox = new CMvdRectangleF(item.BoxInfo.CenterX, item.BoxInfo.CenterY, item.BoxInfo.Width, item.BoxInfo.Height);
                    blobBox.Angle = item.BoxInfo.Angle;
                    blobBox.BorderColor = new MVD_COLOR(255, 0, 0, 255);
                    m_lBlobBoxRender1.Add(blobBox);
                    foreach (var Item in item.ContourPoints)
                    {
                        BlobOutline.AddPoint(Item.sX, Item.sY);
                    }
                }
                if (0 != BlobOutline.PointsList.Count)
                {
                    m_stBlobOutline = BlobOutline;
                }
                m_stBinaryImage = m_stBlobFindToolObj.Result.BinaryImage;
                m_stBlobImage = m_stBlobFindToolObj.Result.BlobImage;
                Application.Current.Dispatcher.Invoke(() =>
                {
                    UpdateOutImage();
                });
                ChangeModuleRunStatus(eRunStatus.OK);
                //VisionView.Ins.mWindowHControl.Copy(this.mWindowH);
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
            if (m_stBlobFindToolObj.Result == null)
            {
                AddOutputParam("总面积", "double", null);
                AddOutputParam("blob数量", "double", null);
            }
            else
            {
                AddOutputParam("总面积", "double", m_stBlobFindToolObj.Result.BlobTotalArea);
                AddOutputParam("blob数量", "double", m_stBlobFindToolObj.Result.BlobInfo.Count);
            }


        }

        private void UpdateOutImage()
        {
            try
            {
                switch (OutImgType)
                {
                    case OutImageTypes.原图:
                        mWindowH.Image = DispImage;
                        mWindowH.DrawRectangleFList(m_lBlobBoxRender1);
                        break;
                    case OutImageTypes.二值化图像:
                        if (m_stBinaryImage != null)
                        {
                            mWindowH.Image = m_stBinaryImage;
                        }
                        break;
                    case OutImageTypes.Blob图像:
                        if (m_stBlobImage != null)
                        {
                            mWindowH.Image = m_stBlobImage;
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
