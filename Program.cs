using System;
using System.IO;
using System.Windows.Forms;
using FBroSharp;
using FBroSharp.Const;
using FBroSharp.DataType;

namespace JdUnionConverter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // FBro 框架初始化配置
            string baseCachePath = Path.Combine(Directory.GetCurrentDirectory(), "Cache");

            FBroSharpInitSet set = new FBroSharpInitSet
            {
                cache_path = Path.Combine(baseCachePath, "CachePath") + "\\",
                user_data_path = Path.Combine(baseCachePath, "UserPath") + "\\",
                root_cache_path = baseCachePath + "\\",
                multi_threaded_message_loop = true,
                browser_subprocess_path = Path.Combine(Directory.GetCurrentDirectory(), "FBroSubprocess.exe"),
                locale = "zh-CN",
                persist_session_cookies = true,
                log_severity = FBroSharpLogSeverity.ERROR
            };

            InitEvent init_event = new InitEvent();
            FBroSharpInitControl.EnableHighDPISupport();

            if (!FBroSharpInitControl.InitPro(set, init_event))
            {
                MessageBox.Show("FBro 框架初始化失败！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Console.WriteLine("✅ FBro 框架初始化成功");

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());

            FBroSharpInitControl.Shutdown(false);
        }
    }
}
