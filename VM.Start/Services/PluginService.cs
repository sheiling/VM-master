using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Text;
using VM.Core;
using VM.Start.Attributes;
using VM.Start.Core;
using VM.Start.Models;

namespace VM.Start.Services
{
    public class PluginService
    {
        /// <summary>
        /// 模块插件字典
        /// </summary>
        public static Dictionary<string, PluginsInfo> PluginDic_Module =
            new Dictionary<string, PluginsInfo>();

        /// <summary>
        /// 相机插件字典
        /// </summary>
        public static Dictionary<string, PluginsInfo> PluginDic_Camera =
            new Dictionary<string, PluginsInfo>();

        public static void InitPlugin()
        {

            //string PlugInsDir = Path.Combine(System.Environment.CurrentDirectory, "Plugins\\");

            // Get the root directory of the current application
            string rootDir = AppDomain.CurrentDomain.BaseDirectory;

            // Combine with the "Plugins" folder
            string PlugInsDir = Path.Combine(rootDir, @"../../../../VisionPluginAssemblies");

            if (Directory.Exists(PlugInsDir) == false)
                return; //判断是否存在

            //判断是否是UI.dll
            foreach (var dllFile in Directory.GetFiles(PlugInsDir))
            {
                try
                {
                    FileInfo fi = new FileInfo(dllFile);
                    //判断是否是Plugin.xxxxxxx.dll
                    if (!fi.Name.StartsWith("Plugin.") || !fi.Name.EndsWith(".dll"))
                        continue;

                    Assembly assemPlugIn = Assembly.LoadFrom(fi.FullName);

                    //判断是否继承ModuleBase或者CameraBase
                    foreach (Type type in assemPlugIn.GetTypes())
                    {
                        if (
                            typeof(ModuleBase).IsAssignableFrom(type)
                            || typeof(CameraBase).IsAssignableFrom(type)
                        ) //是ModuleBase或者CameraBase的子类
                        {
                            PluginsInfo info = new PluginsInfo();
                            //获取插件名称
                            if (GetPluginInfo(assemPlugIn, type, ref info))
                            {
                                if (info.Category == "相机")
                                {
                                    PluginDic_Camera[info.ModuleName] = info;
                                }
                                else
                                {
                                    PluginDic_Module[info.ModuleName] = info;
                                }
                            }
                            break;
                        }
                    }
                }
                //加载类库异常抛出在console中显示，不再单独弹出提示框
                catch (ReflectionTypeLoadException ex)
                {
                    StringBuilder sb = new StringBuilder();
                    foreach (Exception exSub in ex.LoaderExceptions)
                    {
                        sb.AppendLine(exSub.Message);
                        FileNotFoundException exFileNotFound = exSub as FileNotFoundException;
                        if (exFileNotFound != null)
                        {
                            if (!string.IsNullOrEmpty(exFileNotFound.FusionLog))
                            {
                                sb.AppendLine("Fusion Log:");
                                sb.AppendLine(exFileNotFound.FusionLog);
                            }
                        }
                        sb.AppendLine();
                    }
                    string errorMessage = sb.ToString();
                    //Display or log the error based on your application.
                }
            }
        }

        /// <summary>
        /// 获取插件类别
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static bool GetPluginInfo(Assembly assemPlugIn, Type type, ref PluginsInfo info)
        {
            try
            {
                System.Attribute[] attributeObjs = System.Attribute.GetCustomAttributes(type);
                foreach (var item in attributeObjs)
                {
                    if (item is ModuleImageNameAttribute)
                    {
                        info.ImageName = (item as ModuleImageNameAttribute).ImageName;
                    }
                    else if (item is CategoryAttribute)
                    {
                        info.Category = (item as CategoryAttribute).Category;
                    }
                    else if (item is DisplayNameAttribute)
                    {
                        info.ModuleName = (item as DisplayNameAttribute).DisplayName;
                    }
                }
                info.ModuleType = type;

                //判断是否包含 ModuleViewBase
                foreach (Type tempType in assemPlugIn.GetTypes())
                {
                    if (typeof(ModuleViewBase).IsAssignableFrom(tempType)) //是ModuleViewBase的子类
                    {
                        info.ModuleViewType = tempType;
                        return true;
                    }
                }
                return true;
            }
            catch (Exception ex) { }
            return false;
        }


    }
}
