using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.Windows;
using VisionDesigner;
using VM.CameraSet;
using VM.Common.Enums;
using VM.Common.EventMgrLib;
using VM.Common.Extension;
using VM.Start.Core;
using VM.Start.Events;
using VM.Start.Models;
using VM.Start.ViewModels.Dock;
using VM.Start.Views.Dock;

namespace VM.Start.Services
{
    [JsonObject(MemberSerialization.OptOut)]
    public class Project
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public Project()
        {
            m_Thread = new Thread(Process);
            m_Thread.IsBackground = true;
            m_Thread.Start();
            ModuleList.CollectionChanged += ModuleList_CollectionChanged;
        }

        #region  属性
        /// <summary>
        /// 模块列表
        /// </summary>
        public ObservableCollection<ModuleBase> ModuleList = new ObservableCollection<ModuleBase>();

        /// <summary>
        /// 输出容器 每个模块 都把自己的输出放到该容器中 第一个KEY是模块名 第二个KEY是变量名
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        public Dictionary<string, Dictionary<string, VarModel>> OutputMap =
            new Dictionary<string, Dictionary<string, VarModel>>();

        //项目信息
        private ProjectInfo? _ProjectInfo;
        public ProjectInfo ProjectInfo
        {
            get
            {
                if (_ProjectInfo == null)
                {
                    _ProjectInfo = new ProjectInfo();
                }
                return _ProjectInfo;
            }
            set { _ProjectInfo = value; }
        }
        /// <summary>
        /// 运行模式
        /// </summary>
        public eRunMode RunMode { set; get; } = eRunMode.None;
        /// <summary>
        /// 线程控制
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        private Thread m_Thread;
        /// <summary>
        /// 线程状态 true执行中 false阻塞中
        /// </summary>
        private bool _ThreadStatus = false;
        public bool ThreadStatus
        {
            get { return _ThreadStatus; }
            set
            {
                _ThreadStatus = value;
                Solution.Ins.SetIsEnable();
            }
        }
        /// <summary>
        /// module容器
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        private Dictionary<string, ModuleBase> _ModuleDic;
        [Newtonsoft.Json.JsonIgnore]
        public Dictionary<string, ModuleBase> ModuleDic
        {
            get
            {
                if (_ModuleDic == null)
                {
                    _ModuleDic = new Dictionary<string, ModuleBase>();
                }
                return _ModuleDic;
            }
            set { _ModuleDic = value; }
        }
        /// <summary>
        /// 控制流程
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        private AutoResetEvent _m_AutoResetEvent = new AutoResetEvent(false);
        [Newtonsoft.Json.JsonIgnore]
        public AutoResetEvent m_AutoResetEvent
        {
            get
            {
                if (_m_AutoResetEvent == null)
                {
                    _m_AutoResetEvent = new AutoResetEvent(false);
                }
                return _m_AutoResetEvent;
            }
            set { _m_AutoResetEvent = value; }
        }
        /// <summary>
        /// module树节点容器 不需要序列化
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        private Dictionary<string, ModuleNameTreeNode> _ModuleTreeNodeMap;
        [Newtonsoft.Json.JsonIgnore]
        public Dictionary<string, ModuleNameTreeNode> ModuleTreeNodeMap
        {
            get
            {
                if (_ModuleTreeNodeMap == null)
                {
                    _ModuleTreeNodeMap = new Dictionary<string, ModuleNameTreeNode>();
                }
                return _ModuleTreeNodeMap;
            }
            set { _ModuleTreeNodeMap = value; }
        }
        /// <summary>
        /// module 树形容器 临时组装 不需要序列化 每次增加和删除后 都要重新组装
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        private ModuleNameTreeNode _BaseTreeNode = new ModuleNameTreeNode("");
        [Newtonsoft.Json.JsonIgnore]
        public ModuleNameTreeNode BaseTreeNode
        {
            get
            {
                if (_BaseTreeNode == null)
                {
                    _BaseTreeNode = new ModuleNameTreeNode("");
                }
                return _BaseTreeNode;
            }
            set { _BaseTreeNode = value; }
        }
        /// <summary>
        /// 正在执行的模块名称
        /// </summary>
        public string ExeModuleName;
        [Newtonsoft.Json.JsonIgnore]
        public bool ContinueRunFlag = false;
        [Newtonsoft.Json.JsonIgnore]
        public AutoResetEvent Breakpoint = new AutoResetEvent(false);
        [Newtonsoft.Json.JsonIgnore]
        public bool BreakpointFlag = false;
        #endregion
        #region  方法
        public bool GetThreadStatus()
        {
            return ThreadStatus;
        }
        /// <summary>
        /// 获取所有模块名称
        /// </summary>
        /// <returns></returns>
        public List<string> GetModuleNameList()
        {
            return ModuleList.Select(c => c.ModuleParam.ModuleName).ToList();
        }
        /// <summary>
        /// 根据模块名称获取Index
        /// </summary>
        /// <returns></returns>
        public int GetModuleIndexByName(string moduelName)
        {
            return ModuleList.FindIndex(c => c.ModuleParam.ModuleName == moduelName);
        }

        /// <summary>
        /// 根据名称获取对应的模块的输出
        /// </summary>
        /// <param name="moduleName"></param>
        /// <param name="varName"></param>
        /// <returns></returns>
        public VarModel GetParamByName(string linkName)
        {
            if (string.IsNullOrEmpty(linkName))
                return null;
            string[] arr = linkName.Split('.');
            if (arr.Length == 2)
            {
                string moduleName = arr[0].Substring(1);
                string varName = arr[1];
                if (moduleName == "全局变量")
                {
                    var data = Solution.Ins.SysVar.Where(o => o.Name == varName).FirstOrDefault();
                    return data;
                }
                else
                {
                    if (OutputMap.ContainsKey(moduleName))
                    {
                        Dictionary<string, VarModel> dic = OutputMap[moduleName];
                        if (dic.ContainsKey(varName))
                        {
                            return dic[varName];
                        }
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// 添加输出
        /// </summary>
        /// <param name="moduleName"></param>
        /// <param name="varName"></param>
        /// <param name="obj"></param>
        public void AddOutputParam(
            ModuleParam moduleParam,
            string varName,
            string varType,
            object obj,
            string note = ""
        )
        {
            if (!this.OutputMap.ContainsKey(moduleParam.ModuleName))
            {
                this.OutputMap[moduleParam.ModuleName] = new Dictionary<string, VarModel>();
            }
            Dictionary<string, VarModel> dictionary = this.OutputMap[moduleParam.ModuleName];
            if (!dictionary.ContainsKey(varName))
            {
                dictionary.Add(
                    varName,
                    new VarModel
                    {
                        ModuleParam = moduleParam,
                        DataType = varType,
                        Name = varName,
                        Value = obj,
                        Note = note
                    }
                );
            }
            else
            {
                if (obj is CMvdImage)
                {
                    dictionary[varName].Value = (CMvdImage)obj;
                }
                else
                {
                    dictionary[varName].DataType = varType;
                    dictionary[varName].Value = obj;
                }
                dictionary[varName].Note = note;
            }
        }

        public void ModuleList_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            ModuleDic.Clear();
            foreach (var item in ModuleList)
            {
                ModuleDic.Add(item.ModuleParam.ModuleName, item);
            }
        }

        /// <summary>
        /// 根据模块名称获取模块实例
        /// </summary>
        /// <returns></returns>
        public ModuleBase GetModuleByName(string moduelName)
        {
            return ModuleList.FirstOrDefault(c => c.ModuleParam.ModuleName == moduelName);
        }

        /// <summary>
        /// 开始运行流程
        /// </summary>
        public void Start()
        {
            if (ThreadStatus == true)
                return;
            foreach (var item in ModuleList)
            {
                item.ModuleParam.FirstRunFlag = true;
            }
            ThreadStatus = true;
            m_AutoResetEvent.Set();
        }

        public void Stop()
        {
            ThreadStatus = false;
            foreach (var item in CameraSetViewModel.Ins.CameraModels)
            {
                item.EventWait.Set();
            }
            foreach (var item in ModuleList)
            {
                item.CancelWait = true;
            }

            EventMgr.Ins.GetEvent<ProjStopEvent>().Publish();
            BreakpointFlag = false;
            Breakpoint.Set();
        }

        /// <summary>
        /// 流程运行
        /// </summary>
        private void Process()
        {
            while (true)
            {
                if (ThreadStatus == false)
                {
                    m_AutoResetEvent.WaitOne(); //阻塞等待
                }
                else
                {
                    if (RunMode == eRunMode.RunOnce || RunMode == eRunMode.RunCycle)
                    {
                        if (!Solution.Ins.QuickMode)
                        {
                            Application.Current.Dispatcher.Invoke(
                                new Action(() =>
                                {
                                    ProcessView.Ins.ClearStatus();
                                })
                            );
                        }
                        Execute();
                    }
                    switch (RunMode)
                    {
                        case eRunMode.None:
                            ThreadStatus = false;
                            //ContinueRunFlag = false;
                            //BreakpointFlag = false;
                            break;
                        case eRunMode.RunOnce:
                            ThreadStatus = false;
                            RunMode = eRunMode.None;
                            //ContinueRunFlag = false;
                            //BreakpointFlag = false;
                            break;
                        case eRunMode.RunCycle:
                            Thread.Sleep(100); //连续运行设置延时时间,以免速度过快
                            break;
                        default:
                            break;
                    }
                }
            }
        }

        public bool ExcuteMultiModuleByName(string moduleName = "", string templateName = null)
        {
            ThreadStatus = true;
            bool flag = Execute(moduleName, templateName);
            ThreadStatus = false;
            return flag;
        }

        /// <summary>
        /// 执行流程
        /// </summary>
        public bool Execute(string moduleName = "", string templateName = null)
        {
            Convert2ModuleNameTreeNode();
            if (ModuleList == null || ModuleList.Count == 0)
                return false;

            ExeModuleName = string.IsNullOrEmpty(moduleName) ? ModuleList[0].ModuleParam.ModuleName : moduleName;
            bool allModulesSuccessful = true;

            while (!string.IsNullOrEmpty(ExeModuleName))
            {
                if (!Solution.Ins.QuickMode)
                {
                    Thread.Sleep(6);
                }
                if (ThreadStatus == false)
                {
                    break; //退出流程
                }

                bool flag = false; //模块执行结果
                bool isNextModuleUpdated = false; //下一个执行的模块是否被逻辑工具修改

                //在此处执行模块
                ModuleParam moduleParam = ModuleDic[ExeModuleName].ModuleParam;
                moduleParam.Status = eRunStatus.Running;
                ModuleDic[ExeModuleName].CancelWait = false;

                // Update UI
                UpdateModuleStatusUI(moduleParam);

                // Execute the module
                flag = templateName != null
                    ? ModuleDic[ExeModuleName].ExeModule(templateName)
                    : ModuleDic[ExeModuleName].ExeModule();

                allModulesSuccessful &= flag; // Track overall success

                if (!Solution.Ins.QuickMode)
                {
                    if (this.Equals(Solution.Ins.CurrentProject))
                    {
                        EventMgr.Ins.GetEvent<ModuleOutChangedEvent>().Publish();
                    }
                    UpdateModuleStatusUI(moduleParam);
                }

                if (!ExeModuleName.StartsWith("&")) //&开头代表模块跳转 非&开头代表不跳转
                {
                    //执行逻辑工具处理
                    LogicMethod(ref moduleParam, flag, ref isNextModuleUpdated);

                    if (!isNextModuleUpdated)
                    {
                        int index = GetModuleIndexByName(ExeModuleName);
                        ExeModuleName = index < ModuleList.Count - 1 && index != -1
                            ? ModuleList[index + 1].ModuleParam.ModuleName
                            : string.Empty;
                    }
                }
                else
                {
                    ExeModuleName = ExeModuleName.Substring(1);
                    Thread.Sleep(20); //连续运行设置延时时间,以免速度过快
                }
            }
            UpdateSelectedNodeUI();
            return allModulesSuccessful;

        }

        private void UpdateModuleStatusUI(ModuleParam moduleParam)
        {
            if (!Solution.Ins.QuickMode)
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    ProcessView.Ins.UpdateStatus(moduleParam);
                }));
            }
        }

        public void UpdateSelectedNodeUI()
        {
            if (ProcessView.SelectedNode == null)
                return;

            ModuleBase moduleObj = Solution.Ins.CurrentProject.GetModuleByName(ProcessView.SelectedNode.DisplayName);
            if (moduleObj == null)
                return;

            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (moduleObj.mWindowH.Image != null && !moduleObj.mWindowH.Image.IsEmpty)
                {
                    VisionViewModel.Ins.UpdateImageAndShapes(
                        moduleObj.mWindowH.Image.Clone(),
                        new ObservableCollection<CMvdShape>(moduleObj.mWindowH._addedShapes)
                    );
                }
                else
                {
                    VisionViewModel.Ins.UpdateImageAndShapes(null, new ObservableCollection<CMvdShape>());
                }
            });
        }

        /// <summary>
        /// 以下逻辑十分复杂 实现了各种循环工具和条件分支深度嵌套跳转 不要轻易修改任何地方!!!
        /// </summary>
        /// <param name="moduleParam"></param>
        /// <param name="flag"></param>
        /// <param name="IsNextModuleUpdate"></param>
        void LogicMethod(ref ModuleParam moduleParam, bool flag, ref bool IsNextModuleUpdate)
        {
            if (moduleParam.PluginName == "条件分支")
            {
                List<string> logicList = ModuleTreeNodeMap[ExeModuleName].Parent.ChildList; //m_ExeModuleName的同级模块名称

                if (
                    flag == false
                    && (ExeModuleName.StartsWith("如果") || ExeModuleName.StartsWith("否则如果"))
                )
                {
                    // 跳转到  下一个否则如果 否则 结束
                    int curIndex = logicList.IndexOf(ExeModuleName); //当前执行模块的位置
                    // 查找一个执行的模块
                    for (int i = curIndex + 1; i < logicList.Count(); i++)
                    {
                        if (
                            logicList[i].StartsWith("否则如果")
                            || logicList[i].StartsWith("否则")
                            || logicList[i].StartsWith("结束")
                        )
                        {
                            ExeModuleName = logicList[i];
                            IsNextModuleUpdate = true;
                            break;
                        }
                    }
                }
                else if (ExeModuleName.StartsWith("结束"))
                {
                    //do nothing
                }
            }
            else if (moduleParam.PluginName == "循环工具")
            {
                List<string> childlist = ModuleTreeNodeMap[ExeModuleName].Parent.ChildList; //m_ExeModuleName的同级模块名称

                //增加禁用是 跳出循环
                if (
                    (flag == false && ExeModuleName.StartsWith("循环开始"))
                    || moduleParam.IsUse == false
                )
                {
                    //从 开始循环 跳转到 结束循环的下一个
                    int curIndex = childlist.IndexOf(ExeModuleName); //当前循环开始的位置
                    // 查找 循环结束
                    for (int i = curIndex + 1; i < childlist.Count(); i++)
                    {
                        if (childlist[i].StartsWith("循环结束"))
                        {
                            ExeModuleName = childlist[i];
                            flag = true;
                            IsNextModuleUpdate = false; //故意写出false 这样后面的代码执行 就会执行 循环结束的下一个模块
                            break;
                        }
                    }
                }
                else if (ExeModuleName.StartsWith("循环结束"))
                {
                    int curIndex = childlist.IndexOf(ExeModuleName); //当前循环结束的位置

                    // 查找 循环开始
                    for (int i = curIndex - 1; i >= 0; i--)
                    {
                        if (childlist[i].StartsWith("循环开始"))
                        {
                            ExeModuleName = childlist[i];
                            break;
                        }
                    }

                    IsNextModuleUpdate = true; //从 结束循环  跳转到 开始循环
                }
            }
            else if (moduleParam.PluginName == "停止循环" && moduleParam.IsUse == true)
            {
                //判断是是否有父类 没有父类 则是不和要求的停止循环,
                if (
                    ModuleTreeNodeMap[ExeModuleName].Parent != null
                    && ModuleTreeNodeMap[ExeModuleName].Parent.Parent != null
                )
                {
                    List<string> parentlist = GetModuleNameList();
                    //从 停止循环 跳转到 结束循环的下一个
                    int curIndex = parentlist.IndexOf(ModuleTreeNodeMap[ExeModuleName].Parent.Name); //当前模块的父节点位置
                    // 查找 循环结束
                    for (int i = curIndex + 1; i < parentlist.Count(); i++)
                    {
                        if (parentlist[i].StartsWith("循环开始")) //如果先找到循环开始 则该停止循环模块是非法的 默认不处理
                        {
                            break;
                        }
                        if (parentlist[i].StartsWith("循环结束")) //没有找到则默认执行下一个
                        {
                            //先将循环开始停止,索引停止后变为-1
                            ModuleParam tempModuleParam = ModuleDic[
                                ModuleTreeNodeMap[ExeModuleName].Parent.Name
                            ].ModuleParam;

                            //PluginManager::Ins().StopModule(tempModuleParam); 停止模块 抽demo 故意注释
                            //
                            ExeModuleName = parentlist[i];
                            flag = true;
                            IsNextModuleUpdate = false; //故意写出false 这样后面的代码执行 就会执行 循环结束的下一个模块
                            break;
                        }
                    }

                    //还需要将当前的循环开始停止, 解决深度嵌套循环的问题 magical 2019-7-22 09:33:27
                    for (int i = curIndex - 1; i >= 0; i--)
                    {
                        if (parentlist[i].StartsWith("循环开始")) //
                        {
                            ModuleParam tempModuleParam = ModuleDic[parentlist[i]].ModuleParam;
                            // PluginManager::Ins().StopModule(tempModuleParam);//将当前循环开始停止 抽demo 故意注释
                            break;
                        }
                    }
                }
            }
            //如果下一个模块是 "否则如果" "否则" , 则直接跳转到结束
            if (moduleParam.PluginName != "条件分支" || flag == true) //条件分支模块返回为true
            {
                int curIndex = GetModuleIndexByName(ExeModuleName);

                if (curIndex < ModuleList.Count() - 1) //判断是否是最后一个
                {
                    string nextModuleName = ModuleList[curIndex + 1].ModuleParam.ModuleName;
                    if (nextModuleName.StartsWith("否则如果") || nextModuleName.StartsWith("否则"))
                    {
                        List<string> logicList;
                        if (moduleParam.PluginName != "条件分支" || ExeModuleName.StartsWith("结束"))
                        {
                            logicList = ModuleTreeNodeMap[ExeModuleName].Parent.Parent.ChildList; //获取父一级的上一级名称 if else
                            curIndex = logicList.IndexOf(
                                ModuleTreeNodeMap[ExeModuleName].Parent.Name
                            );
                        }
                        else
                        {
                            logicList = ModuleTreeNodeMap[ExeModuleName].Parent.ChildList; //获取同级的上一级名称 if else
                            curIndex = logicList.IndexOf(ExeModuleName);
                        }

                        // 查找结束模块
                        for (int i = curIndex + 1; i < logicList.Count(); i++)
                        {
                            if (logicList[i].StartsWith("结束"))
                            {
                                ExeModuleName = logicList[i];
                                IsNextModuleUpdate = true;
                                break;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 转换为树形结构
        /// </summary>
        /// <returns></returns>
        public bool Convert2ModuleNameTreeNode()
        {
            ModuleTreeNodeMap.Clear();
            BaseTreeNode.ChildList.Clear();

            Stack<ModuleNameTreeNode> stack = new Stack<ModuleNameTreeNode>(); //流程列表
            Stack<int> eIndexStack = new Stack<int>(); //循环索引
            int index = 0;

            foreach (var item in ModuleList)
            {
                string moduleName = item.ModuleParam.ModuleName;
                ModuleNameTreeNode node = new ModuleNameTreeNode(moduleName);

                if (moduleName.StartsWith("结束") || moduleName.StartsWith("否则"))
                {
                    if (stack.Count > 0)
                    {
                        stack.Pop();
                    }
                }

                if (stack.Count() > 0)
                {
                    ModuleNameTreeNode parentNameNode = stack.Peek();
                    node.Parent = parentNameNode;
                    parentNameNode.ChildList.Add(moduleName);
                }
                else
                {
                    node.Parent = BaseTreeNode;
                    BaseTreeNode.ChildList.Add(moduleName); //根目录
                }
                ModuleTreeNodeMap.Add(moduleName, node); //放入到容器中 便于查找

                //判断当前节点是否是父节点开始
                if (moduleName.StartsWith("如果") || moduleName.StartsWith("否则"))
                {
                    stack.Push(node);
                }
                ModuleParam moduleParam = ModuleDic[moduleName].ModuleParam;

            }
            return true;
        }

        public void CloseModuleByName(string moduleName)
        {
            var module = ModuleList
                .Where(o => o.ModuleParam.ModuleName == moduleName)
                .FirstOrDefault();
            if (module == null)
                return;
            module.CloseView();
        }
        #endregion

        #region 释放资源

        private bool _disposed = false;  // 标记对象是否已经被释放
        private CancellationTokenSource _cancellationTokenSource;  // 用于取消线程操作

        public void Dispose()
        {
            // 确保资源只被释放一次
            Dispose(true);

            // 告诉垃圾回收器不需要调用析构函数
            GC.SuppressFinalize(this);
        }

        // 释放托管和非托管资源
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
                // 释放托管资源

                // 取消线程操作并等待其结束
                ThreadStatus = false;
                // 释放托管资源
                if (_cancellationTokenSource != null)
                {
                    // 取消正在进行的操作
                    _cancellationTokenSource.Cancel();

                    // 等待线程完成操作，再进行后续资源释放
                    m_Thread?.Join();

                    // 释放取消令牌源资源
                    _cancellationTokenSource.Dispose();
                    _cancellationTokenSource = null;
                }

                // 注销事件
                if (ModuleList != null)
                {
                    ModuleList.CollectionChanged -= ModuleList_CollectionChanged;
                }
            }

            // 释放非托管资源 (如果有的话)
            // 示例: CloseHandle(m_ResourceHandle);

            _disposed = true;
        }

        // 析构函数（如果没有显式调用Dispose()时，回收时会调用）
        ~Project()
        {
            Dispose(false);
        }

        #endregion

    }

    /// <summary>
    /// 用于项目执行顺序控制
    /// </summary>
    public class ModuleNameTreeNode
    {
        public ModuleNameTreeNode Parent = null;
        public string Name;
        public List<string> ChildList = new List<string>();

        public ModuleNameTreeNode(string name)
        {
            Name = name;
        }
    };

}
