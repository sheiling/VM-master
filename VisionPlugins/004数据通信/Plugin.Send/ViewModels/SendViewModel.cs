using Newtonsoft.Json;
using System.ComponentModel;
using VM.Common.Enums;
using VM.Common.EventMgrLib;
using VM.Common.Helper;
using VM.Start.Attributes;
using VM.Start.Common;
using VM.Start.Common.Provide;
using VM.Start.Communacation;
using VM.Start.Core;
using VM.Start.Events;
using VM.Start.Models;
using VM.Start.ViewModels;

namespace Plugin.Send
{
    public enum eEnableEndStr
    {
        Have,
        No,
    }
    [Category("数据通信")]
    [DisplayName("发送文本")]
    [ModuleImageName("Send")]
    [JsonObject(MemberSerialization.OptOut)]
    public class SendViewModel : ModuleBase
    {
        public override bool ExeModule()
        {
            Stopwatch.Restart();
            try
            {
                if (ComKeys == null)
                {
                    ComKeys = new List<string>();
                }
                ComKeys = EComManageer.GetKeys();
                if (CurKey == "")
                {
                    ChangeModuleRunStatus(eRunStatus.NG);
                    return false;
                }
                if (!SendStr.Text.StartsWith("&"))
                {
                    if (eEnableEndstr == eEnableEndStr.Have)
                    {
                        EComManageer.IsSendByHex = IsSendByHex;
                        EComManageer.SendStr(CurKey, SendStr.Value.ToString() + "\r\n");
                    }
                    else
                    {
                        EComManageer.IsSendByHex = IsSendByHex;
                        EComManageer.SendStr(CurKey, SendStr.Value.ToString());
                    }
                }
                else
                {
                    object str = Prj.GetParamByName(SendStr.Text).Value;
                    if (eEnableEndstr == eEnableEndStr.Have)
                    {
                        EComManageer.IsSendByHex = IsSendByHex;
                        EComManageer.SendStr(CurKey, str.ToString() + "\r\n");
                    }
                    else
                    {
                        EComManageer.IsSendByHex = IsSendByHex;
                        EComManageer.SendStr(CurKey, str.ToString());
                    }
                }
                if (Continue)
                {
                    Prj.ExeModuleName = "";
                }
                ChangeModuleRunStatus(eRunStatus.OK);
                return true;
            }
            catch (Exception ex)
            {
                ChangeModuleRunStatus(eRunStatus.NG);
                Logger.GetExceptionMsg(ex);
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
        }

        #region Prop
        private bool _Continue = false;
        public bool Continue
        {
            get { return _Continue; }
            set { _Continue = value; }
        }
        private LinkVarModel _SendStr = new LinkVarModel() { Value = "发送文本" };
        /// <summary>
        /// 发送内容
        /// </summary>
        public LinkVarModel SendStr
        {
            get { return _SendStr; }
            set { _SendStr = value; RaisePropertyChanged(); }
        }
        private bool _IsSendByHex = false;

        public bool IsSendByHex
        {
            get { return _IsSendByHex; }
            set { _IsSendByHex = value; RaisePropertyChanged(); }
        }

        private bool _IsEnableTimeOut = false;
        /// <summary>
        /// 启用超时
        /// </summary>
        public bool IsEnableTimeOut
        {
            get { return _IsEnableTimeOut; }
            set { _IsEnableTimeOut = value; RaisePropertyChanged(); }
        }
        private eEnableEndStr _eEnableEndstr = eEnableEndStr.No;
        public eEnableEndStr eEnableEndstr
        {
            get { return _eEnableEndstr; }
            set { _eEnableEndstr = value; }
        }

        private string _CurKey = "";
        /// <summary>
        /// 当前Key
        /// </summary>

        public string CurKey
        {
            get { return _CurKey; }
            set
            {
                Set(ref _CurKey, value, new Action(() => { Remarks = EComManageer.GetRemarks(_CurKey); }));
            }
        }
        private string _Remarks;
        /// <summary>
        /// 备注
        /// </summary>
        public string Remarks
        {
            get { return _Remarks; }
            set
            {
                Set(ref _Remarks, value);
            }
        }
        public List<string> _ComKeys;
        [Newtonsoft.Json.JsonIgnore]
        public List<string> ComKeys
        {
            get
            {
                if (_ComKeys == null)
                {
                    _ComKeys = new List<string>();
                }
                _ComKeys = EComManageer.GetKeys();
                return _ComKeys;
            }
            set { _ComKeys = value; RaisePropertyChanged(); }
        }

        #endregion
        #region Command
        private void OnVarChanged(VarChangedEventParamModel obj)
        {

            switch (obj.SendName.Split(',')[1])
            {
                case "StringLinkText":
                    SendStr.Text = obj.LinkName;
                    break;
                default:
                    break;
            }
        }
        [Newtonsoft.Json.JsonIgnore]
        private CommandBase _LinkCommand;
        [Newtonsoft.Json.JsonIgnore]
        public CommandBase LinkCommand
        {
            get
            {
                if (_LinkCommand == null)
                {
                    //以类名作为筛选器
                    EventMgr.Ins.GetEvent<VarChangedEvent>().Subscribe(OnVarChanged, o => o.SendName.StartsWith($"{ModuleGuid}"));
                    _LinkCommand = new CommandBase((obj) =>
                    {
                        CommonMethods.GetModuleList(ModuleParam, VarLinkViewModel.Ins.Modules, "string,double,int,bool");
                        EventMgr.Ins.GetEvent<OpenVarLinkViewEvent>().Publish($"{ModuleGuid},StringLinkText");
                    });
                }
                return _LinkCommand;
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
                        var view = this.ModuleView as SendView;
                        if (view != null)
                        {
                            view.Close();
                        }
                    });
                }
                return _ConfirmCommand;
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

        #endregion
    }
}
