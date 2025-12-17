using System;
using System.Reflection;
using System.Windows.Forms;
using FBroSharp;
using FBroSharp.Const;
using FBroSharp.Event;
using FBroSharp.Lib;

namespace JdUnionConverter
{
    public class InitEvent : FBroInitEvent
    {
        public override void OnBeforeCommandLineProcessing(string process_type, IFBroSharpCommandLine cmd)
        {
            cmd.DisableGpuBlockList();
            cmd.DisableGpuCache();
            Console.WriteLine($"OnBeforeCommandLineProcessing: {process_type}");
        }

        public override void OnContextInitialized()
        {
            Console.WriteLine("OnContextInitialized: FBro 上下文初始化完成");
        }

        public override void OnBeforeChildProcessLaunch(IFBroSharpCommandLine command_line)
        {
            Console.WriteLine($"OnBeforeChildProcessLaunch: {command_line.GetProgram()}");
        }

        public override bool OnProcessMessageReceived(IFBroSharpBrowser browser, IFBroSharpFrame frame, FBroSharpProcessId source_process, IFBroSharpProcessMessage message)
        {
            return true;
        }
    }
}
