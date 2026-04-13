using Newtonsoft.Json;
using System.ComponentModel;
using VM.Common.Enums;
using VM.Common.Helper;
using VM.Start.Attributes;
using VM.Start.Common.Provide;
using VM.Start.Communacation;
using VM.Start.Core;

namespace Plugin.Receive
{
    [Category("数据通信")]
    [DisplayName("接收文本")]
    [ModuleImageName("Receive")]
    [JsonObject(MemberSerialization.OptOut)]
    public class ReceiveViewModel : ModuleBase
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
                EComManageer.GetEcomRecStr(CurKey, out RecStr, ReceiveAsHex);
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
            AddOutputParam("接收文本", "string", RecStr);
        }

        #region Prop
        private string RecStr = "";
        private bool _IsEnableTimeOut = false;
        /// <summary>
        /// 启用超时
        /// </summary>
        public bool IsEnableTimeOut
        {
            get { return _IsEnableTimeOut; }
            set { _IsEnableTimeOut = value; RaisePropertyChanged(); }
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
        private List<string> _ComKeys;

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
        private bool _ReceiveAsHex = false;
        public bool ReceiveAsHex
        {
            get { return _ReceiveAsHex; }
            set { _ReceiveAsHex = value; }
        }
        #endregion

        #region Command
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
                        var view = this.ModuleView as ReceiveView;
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

