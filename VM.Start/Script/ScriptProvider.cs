using ICSharpCode.CodeCompletion;
using System.Reflection;
using System.Windows;
using System.Xml;
using VM.Dialogs.Views;
using VM.Events;
using VM.Start.Common;
using VM.Start.Common.Provide;

namespace VM.Start.Script
{
    /// <summary>
    /// This is a simple script provider that adds a few using statements to the C# scripts (.csx files)
    /// </summary>
    public class ScriptProvider : ICSharpScriptProvider
    {
        //需要支持提示的DLL在此处加载,同时也要把命名空间加上
        public static Assembly[] GetRelativeAssemblies()
        {
            return new Assembly[]
            {
                typeof(object).Assembly, //mscorlib
                typeof(Uri).Assembly, //System.dll
                typeof(Enumerable).Assembly, //System.Core.dll
                typeof(MessageBox).Assembly,
                typeof(Logger).Assembly,
                typeof(MessageView).Assembly,
                typeof(CommonMethods).Assembly,
                typeof(SoftwareExitEvent).Assembly,
                typeof(XmlDocument).Assembly,
            };
        }

        //不需要再添加
        public string GetUsing()
        {
            //会自动拼接 加在代码片段前,我们现在使用完整的cs,不需要使用
            return "";
        }

        public string GetVars()
        {
            return ""; //针对.csx的 我们现在使用完整的cs,不需要使用
        }

        public string GetNamespace() => null;
    }
}
