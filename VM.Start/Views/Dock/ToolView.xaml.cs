using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VisionDesigner;
using VM.Common.Enums;
using VM.Common.Helper;
using VM.Dialogs.Views;
using VM.Start.Common.Helper;
using VM.Start.Dialogs.Views;
using VM.Start.Models;
using VM.Start.Services;
using VM.Start.ViewModels.Dock;

namespace VM.Start.Views.Dock
{
    /// <summary>
    /// ToolView.xaml 的交互逻辑
    /// </summary>
    public partial class ToolView : UserControl
    {
        #region Singleton
        private static readonly ToolView _instance = new ToolView();

        private ToolView()
        {
            InitializeComponent();
            this.DataContext = ToolViewModel.Ins;
        }

        public static ToolView Ins => _instance;
        #endregion

        #region  属性
        public List<ModuleNode> ProcessNodeList = new List<ModuleNode>(); //treeview下 所有的moduleNode
        private Dictionary<string, bool> NodesStatusDic = new Dictionary<string, bool>(); //用于保存是否展开的状态 用key作为容器, 刷新前清除容器, 需要保证键值唯一
        public List<ModuleNode> TreeSoureList { get; set; } = new List<ModuleNode>(); //treeview下 绑定的源数据
                                                                                      //
        List<ModuleToolNode>[] toolTreeNodeListes;
        private Cursor m_DragCursor; //拖拽时候的光标
        private bool m_DragMoveFlag; //移动标志
        private double m_MousePressY; //鼠标点下时的y坐标
        private double m_MousePressX; //鼠标点下时的X坐标
        private string m_DragProcessName; //移动位置的时候 模块名称/

        private string MultiSelectedStart { get; set; } //多选下开始的模块名称
        private string MultiSelectedEnd { get; set; } //多选下结束的模块名称
        private int MultiSelectedCount { get; set; } //多选模块总数
        //之前选中的ModuleNode
        public ModuleNode SelectedNode { get; set; }
        public List<string> SelectedProcessNameList { get; set; } = new List<string>(); // 连续选中模式下 选择的module

        #endregion

        #region  事件


        private void ToolView_OnLoaded(object sender, RoutedEventArgs e)
        {
            toolTreeNodeListes = new List<ModuleToolNode>[15];
            for (int i = 0; i < toolTreeNodeListes.Length; i++)
            {
                toolTreeNodeListes[i] = new List<ModuleToolNode>();
            }
            string[] pluginsName = PluginService.PluginDic_Module.Keys.ToArray();
            foreach (var item in pluginsName)
            {
                if (PluginService.PluginDic_Module[item].Category == "常用工具")
                {
                    toolTreeNodeListes[0].Add(
                        new ModuleToolNode()
                        {
                            Name = PluginService.PluginDic_Module[item].ModuleName,
                            IconImage = new BitmapImage(
                                new Uri(
                                    $"/VM.Start;component/Assets/Images/Tool/{PluginService.PluginDic_Module[item].ImageName}.png",
                                    UriKind.Relative
                                )
                            ),
                        }
                    );
                }
                else if (PluginService.PluginDic_Module[item].Category == "图像处理")
                {
                    toolTreeNodeListes[1].Add(
                        new ModuleToolNode()
                        {
                            Name = PluginService.PluginDic_Module[item].ModuleName,
                            IconImage = new BitmapImage(
                                new Uri(
                                    $"/VM.Start;component/Assets/Images/Tool/{PluginService.PluginDic_Module[item].ImageName}.png",
                                    UriKind.Relative
                                )
                            ),
                        }
                    );
                }
                else if (PluginService.PluginDic_Module[item].Category == "检测识别")
                {
                    toolTreeNodeListes[2].Add(
                        new ModuleToolNode()
                        {
                            Name = PluginService.PluginDic_Module[item].ModuleName,
                            IconImage = new BitmapImage(
                                new Uri(
                                    $"/VM.Start;component/Assets/Images/Tool/{PluginService.PluginDic_Module[item].ImageName}.png",
                                    UriKind.Relative
                                )
                            ),
                        }
                    );
                }
                else if (PluginService.PluginDic_Module[item].Category == "颜色处理")
                {
                    toolTreeNodeListes[3].Add(
                        new ModuleToolNode()
                        {
                            Name = PluginService.PluginDic_Module[item].ModuleName,
                            IconImage = new BitmapImage(
                                new Uri(
                                    $"/VM.Start;component/Assets/Images/Tool/{PluginService.PluginDic_Module[item].ImageName}.png",
                                    UriKind.Relative
                                )
                            ),
                        }
                    );
                }
                else if (PluginService.PluginDic_Module[item].Category == "数据通信")
                {
                    toolTreeNodeListes[4].Add(
                        new ModuleToolNode()
                        {
                            Name = PluginService.PluginDic_Module[item].ModuleName,
                            IconImage = new BitmapImage(
                                new Uri(
                                    $"/VM.Start;component/Assets/Images/Tool/{PluginService.PluginDic_Module[item].ImageName}.png",
                                    UriKind.Relative
                                )
                            ),
                        }
                    );
                }

            }
            SetListItemsSource();

        }


        /// <summary>
        /// 创建流程
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnCreateProcess_Click(object sender, RoutedEventArgs e)
        {
            Solution.Ins.CurrentProjectID = Solution.Ins.CreateProject(eProjectType.Process);
            UpdateTree("LastNode");
        }

        /// <summary>
        /// 删除流程
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnDeleteProcess_Click(object sender, RoutedEventArgs e)
        {
            MessageView messageView = MessageView.Ins;
            messageView.MessageBoxShow($"确认删除流程吗?", eMsgType.Warn, MessageBoxButton.OKCancel);
            if (messageView.DialogResult == true)
            {
                if (processTree.SelectedItem == null)
                    return;
                var selectedModule = processTree.SelectedItem as ModuleNode;
                if (selectedModule == null)
                    return;
                var item = Solution.Ins.ProjectList
                    .Where(o => o.ProjectInfo.ProcessName == selectedModule.DisplayName)
                    .FirstOrDefault();
                if (item == null)
                    return;
                Solution.Ins.ProjectList.Remove(item);
                if (Solution.Ins.ProjectList.Count > 0)
                {
                    Solution.Ins.CurrentProjectID = Solution.Ins.ProjectList[0]
                        .ProjectInfo
                        .ProjectID;
                    Solution.Ins.CurrentProject = Solution.Ins.GetProjectById(
                        Solution.Ins.CurrentProjectID
                    );
                    if (Solution.Ins.CurrentProject == null)
                    {
                        processTree.ItemsSource = null;
                        ProcessView.Ins.moduleTree.ItemsSource = null;
                        return;
                    }
                }
                else
                {
                    Solution.Ins.CurrentProjectID = -1;
                    Solution.Ins.CurrentProject = null;
                }
                UpdateTree("LastNode");
                VisionViewModel.Ins.UpdateImageAndShapes(null, new ObservableCollection<CMvdShape>());
                ProcessView.Ins.UpdateTree();
            }



        }

        /// <summary>
        /// 检索模块事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void tbSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            var tb = sender as TextBox;
            if (tb.Text == "")
            {
                SetListItemsSource();
            }
            else
            {
                ModuleToolNode[] tool;
                tool = toolTreeNodeListes[0].Where(o => o.Name.Contains(tb.Text)).ToArray();
                if (tool.Length > 0)
                {
                    listBoxCommonTools.ItemsSource = null;
                    listBoxCommonTools.ItemsSource = tool;
                    expCommonTools.Visibility = Visibility.Visible;
                    expCommonTools.IsExpanded = true;
                }
                else
                {
                    expCommonTools.Visibility = Visibility.Collapsed;
                }

                tool = toolTreeNodeListes[1].Where(o => o.Name.Contains(tb.Text)).ToArray();
                if (tool.Length > 0)
                {
                    listBoxImageProcessing.ItemsSource = null;
                    listBoxImageProcessing.ItemsSource = tool;
                    expImageProcessing.Visibility = Visibility.Visible;
                    expImageProcessing.IsExpanded = true;
                }
                else
                {
                    expImageProcessing.Visibility = Visibility.Collapsed;
                }
                tool = toolTreeNodeListes[2].Where(o => o.Name.Contains(tb.Text)).ToArray();
                if (tool.Length > 0)
                {
                    listBoxDetection.ItemsSource = null;
                    listBoxDetection.ItemsSource = tool;
                    expDetection.Visibility = Visibility.Visible;
                    expDetection.IsExpanded = true;
                }
                else
                {
                    expDetection.Visibility = Visibility.Collapsed;
                }
                tool = toolTreeNodeListes[3].Where(o => o.Name.Contains(tb.Text)).ToArray();
                if (tool.Length > 0)
                {
                    listColorProcessing.ItemsSource = null;
                    listColorProcessing.ItemsSource = tool;
                    expColorProcessing.Visibility = Visibility.Visible;
                    expColorProcessing.IsExpanded = true;
                }
                else
                {
                    expCommunication.Visibility = Visibility.Collapsed;
                }
                tool = toolTreeNodeListes[4].Where(o => o.Name.Contains(tb.Text)).ToArray();
                if (tool.Length > 0)
                {
                    listCommunication.ItemsSource = null;
                    listCommunication.ItemsSource = tool;
                    expCommunication.Visibility = Visibility.Visible;
                    expCommunication.IsExpanded = true;
                }
                else
                {
                    expCommunication.Visibility = Visibility.Collapsed;
                }
            }
        }

        /// <summary>
        /// 拖拽事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void toolTree_GiveFeedback(object sender, GiveFeedbackEventArgs e)
        {
            e.UseDefaultCursors = false;
            Mouse.SetCursor(m_DragCursor);
            e.Handled = true;
        }

        /// <summary>
        /// 鼠标按下事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void toolTree_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (Solution.Ins.GetStates())
                return;
            ListBox listbox = (ListBox)sender;

            //获取鼠标位置的TreeViewItem 然后选中
            Point pt = e.GetPosition(listbox);
            HitTestResult result = VisualTreeHelper.HitTest(listbox, pt);
            if (result == null)
                return;

            ListBoxItem selectedItem = WPFElementTool.FindVisualParent<ListBoxItem>(result.VisualHit);

            if (selectedItem != null)
            {
                selectedItem.IsSelected = true;

                ModuleToolNode toolTreeNode = listbox.SelectedItem as ModuleToolNode;
                if (toolTreeNode != null && toolTreeNode.IsCategory == false)
                {
                    m_DragCursor = WPFCursorTool.CreateCursor(
                        200,
                        30,
                        13,
                        ImageTool.ImageSourceToBitmap(toolTreeNode.IconImage),
                        24,
                        toolTreeNode.Name
                    );
                    DragDropModel data = new DragDropModel()
                    {
                        Name = toolTreeNode.Name,
                        SourceName = "tool"
                    };
                    DragDrop.DoDragDrop(listbox, data, DragDropEffects.Copy); //增加模块是 copy
                    //
                }
                else if (toolTreeNode != null && toolTreeNode.IsCategory == true)
                {
                    e.Handled = true;
                }
            }


        }

        /// <summary>
        /// 将滚动事件传递给上层控件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void listBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var listbox = sender as System.Windows.Controls.ListBox;
            var eventArg = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta);
            eventArg.RoutedEvent = UIElement.MouseWheelEvent;
            eventArg.Source = sender;
            listbox.RaiseEvent(eventArg);
        }

        //鼠标左键弹起
        private void processTree_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (IsMultiSelectedModel() == true && Keyboard.Modifiers != ModifierKeys.Shift) //鼠标弹起 多选模式 取消显示
            {
                CancelMultiSelect();
            }
        }
        private void processTree_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            //获取鼠标位置的TreeViewItem 然后选中
            Point pt = e.GetPosition(processTree);
            HitTestResult result = VisualTreeHelper.HitTest(processTree, pt);
            if (result == null)
                return;
            TreeViewItem selectedItem = WPFElementTool.FindVisualParent<TreeViewItem>(
                result.VisualHit
            );

            if (selectedItem != null)
            {
                selectedItem.Focus();
            }
        }
        private void processTree_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            m_DragMoveFlag = false;
        }

        private void processTree_SelectedItemChanged(
            object sender,
            RoutedPropertyChangedEventArgs<object> e
        )
        {
            ModuleNode moduleNode = processTree.SelectedItem as ModuleNode;
            if (moduleNode == null)
                return;
            Solution.Ins.CurrentProjectID = moduleNode.ProjectID;
            Solution.Ins.CurrentProject = Solution.Ins.GetProjectById(
                Solution.Ins.CurrentProjectID
            );
            ProcessView.Ins.UpdateTree();
        }

        //拖拽的时候 鼠标移动
        private void processTree_DragOver(object sender, DragEventArgs e)
        {
            //获取鼠标位置的TreeViewItem 然后选中
            Point pt = e.GetPosition(processTree);
            HitTestResult result = VisualTreeHelper.HitTest(processTree, pt);
            if (result == null)
                return;
            TreeViewItem selectedItem = WPFElementTool.FindVisualParent<TreeViewItem>(
                result.VisualHit
            );

            if (selectedItem != null)
            {
                selectedItem.IsSelected = true;
                ModuleNode node = selectedItem.DataContext as ModuleNode;

                if (SelectedNode != null)
                {
                    if (SelectedNode.Name != node.Name) //名称不一样说明更换了module  恢复之前的下划线
                    {
                        SelectedNode.DragOverHeight = 1;
                    }
                }
                SelectedNode = node;
                SelectedNode.DragOverHeight = 3; //划过的时候高度变为2
            }

            //获取treeview本身的 ScrollViewer
            TreeViewAutomationPeer lvap = new TreeViewAutomationPeer(processTree);
            ScrollViewerAutomationPeer svap =
                lvap.GetPattern(PatternInterface.Scroll) as ScrollViewerAutomationPeer;
            ScrollViewer scroll = svap.Owner as ScrollViewer;

            pt = e.GetPosition(processTree);

            if (processTree.ActualHeight - pt.Y <= 50)
            {
                scroll.ScrollToVerticalOffset(scroll.VerticalOffset + 10);
            }
            if (Math.Abs(pt.Y) <= 50)
            {
                scroll.ScrollToVerticalOffset(scroll.VerticalOffset - 10);
            }
        }

        //拖拽的时候 离开区域
        private void processTree_DragLeave(object sender, DragEventArgs e)
        {
            if (SelectedNode != null)
            {
                SelectedNode.DragOverHeight = 1; // 恢复之前的下划线
            }
        }

        //拖拽丢下数据
        private void processTree_Drop(object sender, DragEventArgs e)
        {
            DragDropModel model = e.Data.GetData("VM.Start.Models.DragDropModel") as DragDropModel;
            if (model == null || model.SourceName != "processTree")
                return;
            if (SelectedNode != null) // 恢复之前的下划线
            {
                SelectedNode.DragOverHeight = 1;
            }
            if (e.AllowedEffects == DragDropEffects.Move) //表示移动位置
            {
                if (model.Name != null && SelectedNode != null)
                {
                    string processStartName = model.Name;
                    if (processStartName != SelectedNode.Name) //自己不能移动到自己下面
                    {
                        if (IsMultiSelectedModel() == true)
                        {
                            ChangeProcessPos(
                                MultiSelectedStart,
                                MultiSelectedEnd,
                                SelectedNode.Name,
                                true
                            );
                        }
                        else
                        {
                            ChangeProcessPos(
                                processStartName,
                                processStartName,
                                SelectedNode.Name,
                                true
                            );
                        }
                    }
                }
            }
        }

        //是否是在多选模式下
        private bool IsMultiSelectedModel()
        {
            foreach (ModuleNode moduleNode in ProcessNodeList)
            {
                if (moduleNode.IsMultiSelected == true)
                {
                    return moduleNode.IsMultiSelected;
                }
            }

            return false;
        }

        private void ChangeProcessPos(
            string processStartName,
            string processEndName,
            string relativeProcessName,
            bool isNext
        )
        {
            if (processStartName == relativeProcessName)
            {
                return; //名称相同则不修改
            }

            List<string> processNameList = Solution.Ins.ProjectList
                .Select(c => c.ProjectInfo.ProcessName)
                .ToList();

            if (processStartName != processEndName)
            {
                List<string> tempList = Solution.Ins.ProjectList
                    .Select(c => c.ProjectInfo.ProcessName)
                    .ToList(); //必须先准备一个副本 不能在foreach里删除自己的元素,会导致跌倒器更新错位

                int startIndex = processNameList.IndexOf(processStartName);
                int endIndex = processNameList.IndexOf(processEndName);

                for (int i = startIndex; i < endIndex + 1; i++)
                {
                    processNameList.Remove(tempList[i]); //先删除
                    int index = processNameList.IndexOf(relativeProcessName);
                    processNameList.Insert(index + 1, tempList[i]); //插入
                    relativeProcessName = tempList[i];
                }
            }
            else
            {
                if (!processStartName.StartsWith("文件夹"))
                {
                    //先删除
                    processNameList.Remove(processStartName);

                    //获取定位模块的位置
                    int index = processNameList.IndexOf(relativeProcessName);

                    if (index == -1 && isNext == true) //添加在首
                    {
                        processNameList.Insert(0, processStartName);
                    }
                    else if (index == -1 && isNext == false) //添加在末尾
                    {
                        processNameList.Add(processStartName);
                    }
                    else if (index != -1 && isNext == true) //插在后面
                    {
                        processNameList.Insert(index + 1, processStartName);
                    }
                    else if (index != -1 && isNext == false) //插在前面
                    {
                        processNameList.Insert(index, processStartName);
                    }
                }
                else if (Regex.IsMatch(processStartName, "文件夹[0-9]*$"))
                {
                    List<string> brotherList;
                    if (
                        ProcessNodeList
                            .FirstOrDefault(c => c.Name == processStartName)
                            .ParentModuleNode != null
                    )
                    {
                        //获取同级别的下一个结束
                        brotherList = ProcessNodeList
                            .FirstOrDefault(c => c.Name == processStartName)
                            .ParentModuleNode.Children.Select(c => c.Name)
                            .ToList();
                    }
                    else
                    {
                        brotherList = TreeSoureList.Select(c => c.Name).ToList();
                    }

                    int curIndex = brotherList.IndexOf(processStartName); //当前模块的位置

                    string endModuleName = "";
                    // 在同级模块查找结束模块
                    for (int i = curIndex + 1; i < brotherList.Count(); i++)
                    {
                        string endModuleStartName = "";
                        if (Regex.IsMatch(processStartName, "文件夹[0-9]*$"))
                        {
                            endModuleStartName = "文件夹结束";
                        }
                        if (brotherList[i].StartsWith(endModuleStartName))
                        {
                            endModuleName = brotherList[i];
                            break;
                        }
                    }

                    curIndex = processNameList.IndexOf(processStartName); //当前模块的位置
                    int endIndex = processNameList.IndexOf(endModuleName); //结束的位置

                    List<string> tempList = CloneObject.DeepCopy<List<string>>(processNameList); //必须先准备一个副本 不能在foreach里删除自己的元素,会导致跌倒器更新错位

                    //获取定位模块的位置
                    for (int i = curIndex; i < endIndex + 1; i++)
                    {
                        processNameList.Remove(tempList[i]); //先删除
                        int index = processNameList.IndexOf(relativeProcessName);
                        processNameList.Insert(index + 1, tempList[i]); //插入
                        relativeProcessName = tempList[i];
                    }
                }
            }

            //根据新的modulenameList 重新调整ModuleInfoList
            List<Project> tempModuleInfoList = new List<Project>();

            foreach (string moduleName in processNameList)
            {
                tempModuleInfoList.Add(
                    Solution.Ins.ProjectList.FirstOrDefault(
                        c => c.ProjectInfo.ProcessName == moduleName
                    )
                );
            }

            Solution.Ins.ProjectList = tempModuleInfoList;

            UpdateTree(processStartName);
        }
        #endregion

        #region  方法

        /// <summary>
        /// 获取结构树的展开状态
        /// </summary>
        /// <param name="nodes"></param>
        private void GetTreeNodesStatus(ItemsControl control)
        {
            if (control != null)
            {
                foreach (object item in control.Items)
                {
                    TreeViewItem treeItem =
                        control.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;

                    if (treeItem != null && treeItem.HasItems)
                    {
                        ModuleNode moduleNode = treeItem.DataContext as ModuleNode;
                        NodesStatusDic[moduleNode.Name] = treeItem.IsExpanded;

                        GetTreeNodesStatus(treeItem as ItemsControl);
                    }
                }
            }
        }

        private void processTree_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (m_DragMoveFlag == true)
            {
                Point pt = e.GetPosition(processTree);
                if (Math.Abs(pt.Y - m_MousePressY) > 10 || Math.Abs(pt.X - m_MousePressX) > 10) //在y方向差异10像素 才开始拖动
                {
                    string showText = "";
                    int width = 0;
                    if (IsMultiSelectedModel() == true)
                    {
                        showText = $"[{MultiSelectedStart}] ~ [{MultiSelectedEnd}]";
                        width = 400;
                    }
                    else
                    {
                        width = 200;
                        showText = SelectedNode.Name;
                    }
                    m_DragCursor = WPFCursorTool.CreateCursor(
                        width,
                        30,
                        13,
                        ImageTool.ImageSourceToBitmap(SelectedNode.IconImage),
                        32,
                        showText
                    );
                    m_DragMoveFlag = false;
                    DragDropModel data = new DragDropModel()
                    {
                        Name = m_DragProcessName,
                        SourceName = "processTree"
                    };
                    DragDrop.DoDragDrop(processTree, data, DragDropEffects.Move);
                }
            }
        }

        //拖拽的时候鼠标样式
        private void processTree_GiveFeedback(object sender, GiveFeedbackEventArgs e)
        {
            e.UseDefaultCursors = false;
            Mouse.SetCursor(m_DragCursor);
            e.Handled = true;
        }

        //按键事件
        private void processTree_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.KeyboardDevice.Modifiers == ModifierKeys.Shift)
            {
                //只按下了shift 则开始记录是从那里开始连续选中
                if (SelectedNode != null && !SelectedProcessNameList.Contains(SelectedNode.Name))
                {
                    SelectedProcessNameList.Add(SelectedNode.Name);
                }
            }
        }

        //取消多选样式
        public void CancelMultiSelect()
        {
            //点击的时候取消 多重选择效果
            foreach (ModuleNode item in ProcessNodeList)
            {
                item.IsMultiSelected = false;
            }
            SelectedProcessNameList.Clear();
            MultiSelectedCount = 0;
        }

        private void processTree_PreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) { }
        }

        private void processTree_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (processTree.Items.Count == 0)
            {
                processTree.Focus(); //在没有任何元素的时候 需要这几句来获得焦点
                return;
            }

            //获取鼠标位置的TreeViewItem 然后选中
            Point pt = e.GetPosition(processTree);
            HitTestResult result = VisualTreeHelper.HitTest(processTree, pt);
            if (result == null)
                return;

            TreeViewItem selectedItem = WPFElementTool.FindVisualParent<TreeViewItem>(
                result.VisualHit
            );

            if (selectedItem != null)
            {
                SelectedNode = selectedItem.DataContext as ModuleNode;
            }

            if (Keyboard.Modifiers == ModifierKeys.Shift) //按住shift 多选
            {
                MultiSelect();
                e.Handled = true;
                return;
            }

            if (selectedItem != null)
            {
                SelectedNode = selectedItem.DataContext as ModuleNode;
                selectedItem.IsSelected = true;
            }

            //靠近滚轮则不执行拖动
            if (processTree.ActualWidth - pt.X > 80)
            {
                if (SelectedNode != null && SelectedNode.IsCategory == false)
                {
                    m_MousePressY = pt.Y;
                    m_MousePressX = pt.X;
                    m_DragProcessName = SelectedNode.Name;
                    m_DragMoveFlag = true;
                }
            }
        }


        /// <summary>
        /// 选中指定名字的node
        /// </summary>
        /// <param name="nodes"></param>
        private void SelectNode(string name)
        {
            switch (name)
            {
                case "LastNode":
                    foreach (ModuleNode item in TreeSoureList)
                    {
                        item.IsSelected = false;
                    }
                    if (TreeSoureList != null && TreeSoureList.Count > 0)
                    {
                        TreeSoureList.Last().IsSelected = true;
                    }
                    break;
                default:
                    foreach (ModuleNode item in TreeSoureList)
                    {
                        if (item.ModuleInfo == null)
                            break;
                        if (item.ModuleInfo.ModuleParam.ModuleName == name)
                        {
                            item.IsSelected = true;
                        }
                        else
                        {
                            item.IsSelected = false;
                        }
                    }
                    break;
            }
            processTree.ItemsSource = TreeSoureList.ToList();
        }

        /// <summary>
        /// 添加一个模块
        /// </summary>
        /// <param name="selectedNoteName"></param>
        public void UpdateTree(string selectedNoteName = "")
        {
            ProcessNodeList.Clear();
            NodesStatusDic.Clear();
            GetTreeNodesStatus(processTree); //保存展开节点信息

            List<Project> projectDic = Solution.Ins.ProjectList; //模块信息

            //将父节点放入栈容器
            Stack<ModuleNode> s_ParentItemStack = new Stack<ModuleNode>();
            TreeSoureList.Clear();
            for (int i = 0; i < projectDic.Count; i++)
            {
                Project project = projectDic[i];
                if (project == null)
                    return;
                ModuleNode nodeItem = new ModuleNode(project);
                ProcessNodeList.Add(nodeItem);

                if (project.ProjectInfo.ProjectType == eProjectType.Process)
                {
                    if (s_ParentItemStack.Count > 0)
                    {
                        s_ParentItemStack.Pop();
                    }
                }

                if (s_ParentItemStack.Count > 0)
                {
                    nodeItem.Hierarchy = s_ParentItemStack.Count; //层级
                    ModuleNode parentItem = s_ParentItemStack.Peek();

                    nodeItem.ParentModuleNode = parentItem;
                    parentItem.Children.Add(nodeItem);
                }
                else
                {
                    nodeItem.Hierarchy = 0;

                    nodeItem.ParentModuleNode = null;
                    TreeSoureList.Add(nodeItem); //根目录
                }

                //判断当前节点是否是父节点开始
                if (project.ProjectInfo.ProjectType == eProjectType.Process)
                {
                    s_ParentItemStack.Push(nodeItem);
                }
            }
            SelectNode(selectedNoteName);
        }

        //多选
        private void MultiSelect()
        {
            if (SelectedNode == null)
                return;

            SelectedProcessNameList.Add(SelectedNode.Name);

            //获取多选的module的index
            Dictionary<int, string> dic = new Dictionary<int, string>();
            foreach (string moduleName in SelectedProcessNameList)
            {
                dic[
                    Solution.Ins.ProjectList.FindIndex(c => c.ProjectInfo.ProcessName == moduleName)
                ] = moduleName;
            }

            //从小到大全部选中
            foreach (ModuleNode moduleNode in ProcessNodeList)
            {
                int index = Solution.Ins.ProjectList.FindIndex(
                    c => c.ProjectInfo.ProcessName == moduleNode.Name
                );
                if (index >= dic.Keys.Min() && index <= dic.Keys.Max())
                {
                    if (moduleNode.Name.Contains("否则"))
                    {
                        string startName = ""; //查找否则 否则如果的 起始模块名称
                        string endName = "";
                        // NativeFun.GetStartEndModuleNameByElse(this. ProjectInfo.ProjectID, moduleNode.ModuleInfo.ModuleName, out startName, out endName);
                        SelectedProcessNameList.Add(startName);
                        SelectedProcessNameList.Add(endName);
                    }
                    else
                    {
                        string endModuleName = ""; //获得其结束模块
                        //  NativeFun.GetEndModuleNameByStartName(moduleNode.ModuleInfo.ModuleName, out endModuleName);
                        //这里将其修改为判断
                        if (Regex.IsMatch(moduleNode.Name, "文件夹[0-9]*$"))
                        {
                            endModuleName = moduleNode.Name.Replace("文件夹", "文件夹结束");
                        } //还可以自己添加其他的

                        if (endModuleName != "")
                        {
                            SelectedProcessNameList.Add(endModuleName);
                        }

                        string startModuleName = ""; //获得开始模块
                        //   NativeFun.GetStartModuleNameByEndName(moduleNode.ModuleInfo.ModuleName, out startModuleName);
                        if (Regex.IsMatch(moduleNode.Name, "文件夹结束[0-9]*$"))
                        {
                            startModuleName = moduleNode.Name.Replace("文件夹结束", "文件夹");
                        } //还可以自己添加其他的

                        if (startModuleName != "")
                        {
                            SelectedProcessNameList.Add(startModuleName);
                        }
                    }
                }
            }

            //重新计算选择的范围
            foreach (string moduleName in SelectedProcessNameList)
            {
                dic[
                    Solution.Ins.ProjectList.FindIndex(c => c.ProjectInfo.ProcessName == moduleName)
                ] = moduleName;
            }

            MultiSelectedStart = dic[dic.Keys.Min()];
            MultiSelectedEnd = dic[dic.Keys.Max()];
            MultiSelectedCount = dic.Keys.Max() - dic.Keys.Min() + 1;
            //将结束模块也加入
            foreach (ModuleNode moduleNode in ProcessNodeList)
            {
                int index = Solution.Ins.ProjectList.FindIndex(
                    c => c.ProjectInfo.ProcessName == moduleNode.Name
                );
                if (index >= dic.Keys.Min() && index <= dic.Keys.Max())
                {
                    moduleNode.IsMultiSelected = true;

                    if (moduleNode.Children.Count > 0)
                    {
                        //如果当前模块含有子类,则选中所有子类
                        MultiSelectModuleNode(moduleNode);
                    }
                }
            }
        }

        private void miDeleteProcess_Click(object sender, RoutedEventArgs e)
        {
            btnDeleteProcess_Click(null, null);
        }

        private void miRename_Click(object sender, RoutedEventArgs e)
        {
            if (processTree.SelectedItem == null)
                return;
            EditRemarksView editView = EditRemarksView.Ins;
            ModuleNode node = (processTree.SelectedItem as ModuleNode);
            if (node == null)
                return;
            string moduleName = node.DisplayName;
            string name = editView.MessageBoxShow(moduleName);
            if (editView.DialogResult == true)
            {
                foreach (var item in Solution.Ins.ProjectList)
                {
                    if (item.ProjectInfo.ProcessName == name)
                    {
                        MessageView.Ins.MessageBoxShow("名称重复！", eMsgType.Warn);
                        return;
                    }
                }
                node.DisplayName = name;
                var pro = Solution.Ins.ProjectList
                    .Where(o => o.ProjectInfo.ProcessName == moduleName)
                    .First();
                if (pro == null)
                    return;
                pro.ProjectInfo.ProcessName = name;
                processTree.ItemsSource = TreeSoureList.ToList();
            }
        }

        /// <summary>
        /// 遍历 获取当前ModuleNode下所有的子类,并设为multiselected=true
        /// </summary>
        /// <param name="nodes"></param>
        private void MultiSelectModuleNode(ModuleNode moduleNode)
        {
            if (moduleNode != null)
            {
                foreach (ModuleNode item in moduleNode.Children)
                {
                    item.IsMultiSelected = true;

                    if (item.Children.Count > 0)
                    {
                        MultiSelectModuleNode(item);
                    }
                }
            }
        }

        private void SetListItemsSource()
        {
            listBoxCommonTools.ItemsSource = null;
            listBoxImageProcessing.ItemsSource = null;
            listBoxDetection.ItemsSource = null;
            listColorProcessing.ItemsSource = null;
            listCommunication.ItemsSource = null;

            listBoxCommonTools.ItemsSource = toolTreeNodeListes[0];
            listBoxImageProcessing.ItemsSource = toolTreeNodeListes[1];
            listBoxDetection.ItemsSource = toolTreeNodeListes[2];
            listColorProcessing.ItemsSource = toolTreeNodeListes[3];
            listCommunication.ItemsSource = toolTreeNodeListes[4];

            expCommonTools.Visibility = Visibility.Visible;
            expImageProcessing.Visibility = Visibility.Visible;
            expDetection.Visibility = Visibility.Visible;
            expColorProcessing.Visibility = Visibility.Visible;
            expCommunication.Visibility = Visibility.Visible;

        }

        /// <summary>
        /// 流程选择接口
        /// </summary>
        /// <param name="processName">要选择的流程名称</param>
        public bool SelectProject(string processName)
        {
            // 检查是否有可用的项目
            if (Solution.Ins.ProjectList == null || Solution.Ins.ProjectList.Count == 0)
            {
                MessageView.Ins.MessageBoxShow("没有可用的项目，请检查配置！", eMsgType.Error);
                return false;
            }

            // 查找指定流程名称对应的索引
            int index = Solution.Ins.ProjectList.FindIndex(p => p.ProjectInfo.ProcessName == processName);
            bool flag = (index == -1 ? false : true);
            // 如果找不到对应流程名称，选择第一个项目并弹出提示
            if (index == -1)
            {
                index = 0; // 默认选择第一个流程
                MessageView.Ins.MessageBoxShow($"未找到流程名称 '{processName}'，已选择默认流程：{Solution.Ins.ProjectList[0].ProjectInfo.ProcessName}", eMsgType.Error);
            }

            // 更新当前项目和项目ID
            Solution.Ins.CurrentProjectID = index;
            Solution.Ins.CurrentProject = Solution.Ins.GetProjectById(index);

            // 更新TreeView选中状态
            var item = processTree.ItemContainerGenerator.ContainerFromIndex(index) as TreeViewItem;
            if (item != null)
            {
                item.IsSelected = true;
            }

            // 刷新视图
            ProcessView.Ins.UpdateTree();
            return flag;
        }

        /// <summary>
        /// 流程选择接口
        /// </summary>
        /// <param name="processName">要选择的流程名称</param>
        public bool SelectProject(int processID)
        {
            // 检查是否有可用的项目
            if (Solution.Ins.ProjectList == null || Solution.Ins.ProjectList.Count == 0)
            {
                MessageView.Ins.MessageBoxShow("没有可用的项目，请检查配置！", eMsgType.Error);
                return false;
            }

            int index = 0;
            bool flag = false;
            if (processID < Solution.Ins.ProjectList.Count && processID >= 0)
            {
                flag = true;
                index = processID;
            }
            else
            {
                index = 0;
                MessageView.Ins.MessageBoxShow($"不存在流程ID{processID}，已选择默认流程：{Solution.Ins.ProjectList[0].ProjectInfo.ProcessName}", eMsgType.Error);
            }

            // 更新当前项目和项目ID
            Solution.Ins.CurrentProjectID = index;
            Solution.Ins.CurrentProject = Solution.Ins.GetProjectById(index);

            // 更新TreeView选中状态
            var item = processTree.ItemContainerGenerator.ContainerFromIndex(index) as TreeViewItem;
            if (item != null)
            {
                item.IsSelected = true;
            }

            // 刷新视图
            ProcessView.Ins.UpdateTree();
            return flag;
        }


        #endregion
    }
}
