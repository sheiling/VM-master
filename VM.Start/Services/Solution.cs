using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.Windows;
using VM.Common.Enums;
using VM.Common.Helper;
using VM.Dialogs.Views;
using VM.Start.Communacation;
using VM.Start.Models;
using VM.Start.Views.Dock;

namespace VM.Start.Services
{
    [JsonObject(MemberSerialization.OptOut)]
    public class Solution : NotifyPropertyBase
    {
        #region 单例模式
        private static Solution _Instance = null;
        public Solution() { }

        public static Solution Ins
        {
            get
            {
                if (_Instance == null)
                {
                    _Instance = new Solution();
                }
                return _Instance;
            }
            set { _Instance = value; }
        }
        #endregion

        #region  属性
        public int CurrentProjectID = -1;
        public Project CurrentProject = null;
        public bool QuickMode = false;

        /// <summary>
        /// 流程列表
        /// </summary>
        public List<Project> ProjectList = new List<Project>();
        /// <summary>
        /// 系统变量
        /// </summary>
        public ObservableCollection<VarModel> SysVar = new ObservableCollection<VarModel>();
        public List<ECommunacation> eCommunacations = new List<ECommunacation>();

        #endregion

        #region  方法

        /// <summary>
        /// 创建解决方案
        /// </summary>
        public void CreateSolution()
        {
            var messageView = MessageView.Ins;
            messageView.MessageBoxShow(
                "创建新的解决方案会覆盖掉当前已有的解决方案，确认继续？",
                eMsgType.Warn,
                MessageBoxButton.OKCancel
            );
            if (messageView.DialogResult == true)
            {
                ToolView.Ins.processTree.ItemsSource = null;
                ProcessView.Ins.moduleTree.ItemsSource = null;
                Ins = new Solution();
                Ins.CreateProject(eProjectType.Process);
                Ins.CreateProject(eProjectType.Process);
                Ins.CreateProject(eProjectType.Process);
                Ins.ProjectList[0].ProjectInfo.ProcessName = "Home";
                Ins.ProjectList[1].ProjectInfo.ProcessName = "主流程";
                Ins.ProjectList[2].ProjectInfo.ProcessName = "End";
                ToolView.Ins.UpdateTree();
            }
        }

        public int CreateProject(eProjectType projectType)
        {
            Project project = new Project();
            project.ProjectInfo.ProjectType = projectType;
            bool flag = false;
            int id = 0;
            do
            {
                flag = true;
                switch (projectType)
                {
                    case eProjectType.Process:
                    case eProjectType.Method:
                        foreach (Project prj in ProjectList)
                        {
                            if (prj.ProjectInfo.ProjectID == id &&
                                (prj.ProjectInfo.ProjectType == eProjectType.Method || prj.ProjectInfo.ProjectType == eProjectType.Process))
                            {
                                id++;
                                flag = false;
                                break;
                            }
                        }
                        break;
                    default:
                        break;

                }
                if (flag == true)
                {
                    break;
                }
            } while (true);
            project.ProjectInfo.ProjectID = id;
            string name = "";
            switch (project.ProjectInfo.ProjectType)
            {
                case eProjectType.Process:
                    name = "流程";
                    break;
                case eProjectType.Method:
                    name = "方法";
                    break;
                case eProjectType.Folder:
                    name = "文件夹";
                    break;
                default:
                    break;
            }
            project.ProjectInfo.ProcessName = name + project.ProjectInfo.ProjectID;
            ProjectList.Add(project);
            CurrentProjectID = project.ProjectInfo.ProjectID;
            CurrentProject = project;
            return id;
        }


        /// <summary>
        /// 获取所有项目运行状态
        /// </summary>
        /// <returns></returns>
        public bool GetStates()
        {
            foreach (Project prj in ProjectList)
            {
                if (prj.GetThreadStatus() == true)
                    return true;
            }
            return false;
        }


        public void SetIsEnable()
        {
            bool running = GetStates();
            if (running == true)
            {
                //CommonMethods.UIAsync(() =>
                //{
                //    IsEnableControl.Ins.Stop = true;
                //    IsEnableControl.Ins.RunCycle = false;
                //    IsEnableControl.Ins.RunOnce = false;
                //    IsEnableControl.Ins.NewSolution = false;
                //    IsEnableControl.Ins.SolutionList = false;
                //    IsEnableControl.Ins.Open = false;
                //    IsEnableControl.Ins.Save = false;
                //    IsEnableControl.Ins.GlobalVar = false;
                //    IsEnableControl.Ins.CameraSet = false;
                //    IsEnableControl.Ins.CommunicationSet = false;
                //    IsEnableControl.Ins.HardwareConfig = false;
                //    IsEnableControl.Ins.UIDesign = false;
                //    ProcessView.Ins.btnRunOnce.Content = "\ue8f0";
                //    ProcessView.Ins.btnRunCycle.Content = "\ue6ef";
                //    ProcessView.Ins.btnRunOnce.ToolTip = "继续运行(F5)";
                //    ProcessView.Ins.btnRunCycle.ToolTip = "逐过程,一步一步运行(F6)";
                //});
            }
            else
            {
                //CommonMethods.UIAsync(() =>
                //{
                //    IsEnableControl.Ins.Stop = false;
                //    IsEnableControl.Ins.RunCycle = true;
                //    IsEnableControl.Ins.RunOnce = true;
                //    IsEnableControl.Ins.NewSolution = true;
                //    IsEnableControl.Ins.SolutionList = true;
                //    IsEnableControl.Ins.Open = true;
                //    IsEnableControl.Ins.Save = true;
                //    IsEnableControl.Ins.GlobalVar = true;
                //    IsEnableControl.Ins.CameraSet = true;
                //    IsEnableControl.Ins.CommunicationSet = true;
                //    IsEnableControl.Ins.HardwareConfig = true;
                //    IsEnableControl.Ins.UIDesign = true;
                //    ProcessView.Ins.btnRunOnce.Content = "\ue67b";
                //    ProcessView.Ins.btnRunCycle.Content = "\ue612";
                //    ProcessView.Ins.btnRunOnce.ToolTip = "当前项目单次执行";
                //    ProcessView.Ins.btnRunCycle.ToolTip = "当前项目连续执行";
                //});
            }
        }

        /// <summary>
        /// 连续运行
        /// </summary>
        public void StartRun()
        {
            ProjectList.ForEach(item =>
            {
                if (
                    item.ProjectInfo.ProjectRunMode == eProjectAutoRunMode.主动执行
                    && item.ProjectInfo.ProcessName != "Home"
                    && item.ProjectInfo.ProcessName != "End"
                )
                {
                    item.RunMode = eRunMode.RunCycle;
                    item.Start();
                }
            });
        }

        /// <summary>
        /// 根据id获取对应的project
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public Project GetProjectById(int id)
        {
            return ProjectList.FirstOrDefault(
                c =>
                    c.ProjectInfo.ProjectID == id
                    && c.ProjectInfo.ProjectType != eProjectType.Folder
            );
        }

        public void LoadCommunacation()
        {
            if (eCommunacations == null)
                return;
            foreach (var item in eCommunacations)
            {
                item.IsConnected = false;
                item.IsHasObjectConnected = false;
            }
            EComManageer.setEcomList(eCommunacations); //将反序列化的LIST转为字典，并连接通信设备
        }

        public void UpdataCommunacation()
        {
            eCommunacations = EComManageer.GetEcomList();
        }
        #endregion

    }
}
