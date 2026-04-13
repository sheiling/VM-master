using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.ComponentModel;
using VM.Common.Enums;
using VM.Common.EventMgrLib;
using VM.Common.Helper;
using VM.Start.Attributes;
using VM.Start.Common;
using VM.Start.Common.Provide;
using VM.Start.Core;
using VM.Start.Events;
using VM.Start.Models;
using VM.Start.Script;
using VM.Start.ViewModels;

namespace Plugin.If
{
    #region enum
    public enum eLinkCommand
    {
        BoolLink,

    }
    #endregion

    [Category("常用工具")]
    [DisplayName("条件分支")]
    [ModuleImageName("If")]
    [JsonObject(MemberSerialization.OptOut)]
    public class IfViewModel : ModuleBase
    {
        private void OnVarChanged(VarChangedEventParamModel obj)
        {

            switch (obj.SendName.Split(',')[1])
            {
                case "BoolLinkText":
                    BoolLinkText = obj.LinkName;
                    break;
                default:
                    break;
            }
        }
        public override bool ExeModule()
        {
            Stopwatch.Restart();
            if (ModuleParam.ModuleName.Contains("否则") || ModuleParam.ModuleName.Contains("结束"))
            {
                if (!ModuleParam.ModuleName.Contains("否则如果"))
                {
                    ChangeModuleRunStatus(eRunStatus.OK);
                    return true;
                }
            }
            try
            {
                if (BoolLink)//链接布尔
                {
                    if (BoolLinkText == null)
                    {
                        ChangeModuleRunStatus(eRunStatus.NG);
                        return false;
                    }
                    object str = Prj.GetParamByName(BoolLinkText).Value;
                    if (str != null && (BoolInversion == false ? bool.Parse(str.ToString()) : !bool.Parse(str.ToString())))
                    {
                        ChangeModuleRunStatus(eRunStatus.OK);
                        return true;
                    }
                    else
                    {
                        ChangeModuleRunStatus(eRunStatus.NG);
                        return false;
                    }
                }
                else if (Expression)//链接表达式
                {
                    if (!IsCompileSuccess)
                    {
                        m_TempScriptSupport.Source = BoolScriptTemplate.GetScriptCode(
                             ModuleParam.ProjectID,
                             ModuleParam.ModuleName,
                             ExpressionString);
                        if (!m_TempScriptSupport.Compile())
                        {
                            IsCompileSuccess = false;
                            ChangeModuleRunStatus(eRunStatus.NG);
                            return false;
                        }
                        else
                        {
                            IsCompileSuccess = true;
                        }
                    }
                    if (m_TempScriptSupport.CodeRun())
                    {
                        ChangeModuleRunStatus(eRunStatus.OK);
                        return true;
                    }
                    else
                    {
                        ChangeModuleRunStatus(eRunStatus.NG);
                        return false;
                    }
                }
                else
                {
                    ChangeModuleRunStatus(eRunStatus.NG);
                    return false;
                }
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

        #region Prop
        [Newtonsoft.Json.JsonIgnore]
        public bool IsCompileSuccess = false;
        [Newtonsoft.Json.JsonIgnore]
        private BoolScriptSupport _m_TempScriptSupport;
        [Newtonsoft.Json.JsonIgnore]
        public BoolScriptSupport m_TempScriptSupport
        {
            get
            {
                if (_m_TempScriptSupport == null)
                {
                    _m_TempScriptSupport = new BoolScriptSupport();
                }
                return _m_TempScriptSupport;
            }
            set { _m_TempScriptSupport = value; }
        }
        [Newtonsoft.Json.JsonIgnore]
        public ExpressionView expressionView;

        private bool _BoolInversion;
        /// <summary>
        /// 逻辑取反
        /// </summary>
        public bool BoolInversion
        {
            get { return _BoolInversion; }
            set { _BoolInversion = value; RaisePropertyChanged(); }
        }

        private bool _BoolLink = true;
        /// <summary>
        /// BoolLink
        /// </summary>
        public bool BoolLink
        {
            get { return _BoolLink; }
            set { _BoolLink = value; RaisePropertyChanged(); }
        }
        private bool _Expression;
        /// <summary>
        /// Expression
        /// </summary>
        public bool Expression
        {
            get { return _Expression; }
            set { _Expression = value; RaisePropertyChanged(); }
        }
        /// <summary>
        /// ExpressionString
        /// </summary>
        private string _ExpressionString;
        public string ExpressionString
        {
            get { return _ExpressionString; }
            set { _ExpressionString = value; RaisePropertyChanged(); }
        }

        private string _BoolLinkText;
        /// <summary>
        /// bool链接文本
        /// </summary>
        public string BoolLinkText
        {
            get { return _BoolLinkText; }
            set { _BoolLinkText = value; RaisePropertyChanged(); }
        }
        [Newtonsoft.Json.JsonIgnore]
        private ObservableCollection<ModuleList> _Modules;
        [Newtonsoft.Json.JsonIgnore]
        public ObservableCollection<ModuleList> Modules
        {
            get
            {
                if (_Modules == null)
                {
                    _Modules = new ObservableCollection<ModuleList>();
                }
                return _Modules;
            }
            set { _Modules = value; }
        }


        #endregion

        #region Command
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
                        CommonMethods.GetModuleList(ModuleParam, VarLinkViewModel.Ins.Modules, "bool");
                        EventMgr.Ins.GetEvent<OpenVarLinkViewEvent>().Publish($"{ModuleGuid},BoolLinkText");
                    });
                }
                return _LinkCommand;
            }
        }
        [Newtonsoft.Json.JsonIgnore]
        private CommandBase _EditCommand;
        [Newtonsoft.Json.JsonIgnore]
        public CommandBase EditCommand
        {
            get
            {
                if (_EditCommand == null)
                {
                    _EditCommand = new CommandBase((obj) =>
                    {
                        if (expressionView == null)
                        {
                            expressionView = new ExpressionView();
                        }
                        CommonMethods.GetModuleList(ModuleParam, Modules);
                        expressionView.tcModuleList.ItemsSource = null;
                        expressionView.tcModuleList.ItemsSource = Modules;
                        expressionView.tcModuleList.SelectedIndex = 0;
                        expressionView.viewModel.m_Param = ModuleParam;
                        if (ExpressionString == null) ExpressionString = "true";
                        expressionView.viewModel.MyEditer.Text = ExpressionString;
                        expressionView.viewModel.m_TempScriptSupport = m_TempScriptSupport;
                        var view = this.ModuleView as IfView;
                        expressionView.Owner = view;
                        expressionView.ShowDialog();
                        if (expressionView.IsCompileSuccess)
                        {
                            IsCompileSuccess = true;
                            ExpressionString = expressionView.viewModel.MyEditer.Text;
                        }
                        else
                        {
                            IsCompileSuccess = false;
                        }
                    });
                }
                return _EditCommand;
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
                        var view = this.ModuleView as IfView;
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
