using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Windows.Forms;
using FBroSharp;
using FBroSharp.Callback;
using FBroSharp.Const;
using FBroSharp.DataType;
using FBroSharp.Event;
using FBroSharp.Lib;
using FBroSharp.Value;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JdUnionConverter
{
    public partial class MainForm : Form
    {
        private IFBroSharpBrowser browser;
        private HttpListener httpListener;
        private bool serverRunning = false;
        private const int SERVER_PORT = 7777;
        private const string SERVER_HOST = "127.0.0.1";
        private const string JD_UNION_URL = "https://union.jd.com/";

        public MainForm()
        {
            InitializeComponent();
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            UpdateStatus("正在启动服务...");
            await StartHttpServer();
            CreateBrowser();
            UpdateStatus($"服务已启动 - http://{SERVER_HOST}:{SERVER_PORT}");
        }

        #region 菜单事件处理

        /// <summary>
        /// 刷新页面
        /// </summary>
        private void menuItemRefresh_Click(object sender, EventArgs e)
        {
            if (browser != null && browser.IsValid)
            {
                browser.Reload();
                UpdateStatus("页面已刷新");
            }
        }

        /// <summary>
        /// 退出程序
        /// </summary>
        private void menuItemExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// 设置Cookie到京东联盟域名
        /// </summary>
        private void menuItemSetCookie_Click(object sender, EventArgs e)
        {
            using (var dialog = new CookieInputDialog("设置Cookie", "请输入要设置的Cookie（格式：name=value 或完整Cookie字符串）："))
            {
                if (dialog.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.CookieText))
                {
                    SetCookieToJdUnion(dialog.CookieText);
                }
            }
        }

        /// <summary>
        /// 获取京东联盟域名的Cookie
        /// </summary>
        private void menuItemGetCookie_Click(object sender, EventArgs e)
        {
            GetCookieFromJdUnion();
        }

        /// <summary>
        /// 清除京东联盟域名的Cookie
        /// </summary>
        private void menuItemClearCookie_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("确定要清除京东联盟的所有Cookie吗？\n清除后需要重新登录。", 
                "确认清除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                ClearJdUnionCookies();
            }
        }

        /// <summary>
        /// 关于对话框
        /// </summary>
        private void menuItemAbout_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "京东联盟转链工具 v1.0\n\n" +
                "功能说明：\n" +
                "• 自动转换京东商品链接为联盟推广链接\n" +
                "• 提供HTTP API接口供外部调用\n" +
                "• 支持Cookie管理\n\n" +
                $"API地址：http://{SERVER_HOST}:{SERVER_PORT}/convert",
                "关于",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        #endregion

        #region Cookie管理方法

        /// <summary>
        /// 设置Cookie到京东联盟域名
        /// </summary>
        private void SetCookieToJdUnion(string cookieString)
        {
            try
            {
                if (browser == null || !browser.IsValid)
                {
                    MessageBox.Show("浏览器未就绪，请稍后再试。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 获取Cookie管理器
                var cookieManager = (FBroSharpCookieManager)browser.GetRequestContext().GetCookieManager();
                if (cookieManager == null)
                {
                    MessageBox.Show("无法获取Cookie管理器", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 解析Cookie字符串，支持多个Cookie用分号分隔
                var cookies = cookieString.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                int successCount = 0;

                foreach (var cookie in cookies)
                {
                    var trimmedCookie = cookie.Trim();
                    var parts = trimmedCookie.Split(new[] { '=' }, 2);
                    
                    if (parts.Length == 2)
                    {
                        string name = parts[0].Trim();
                        string value = parts[1].Trim();

                        // 创建Cookie数据
                        var cookieData = new FBroSharpCookieData
                        {
                            name = name,
                            value = value,
                            domain = ".jd.com",  // 使用.jd.com以便子域名也能访问
                            path = "/",
                            httponly = false,
                            secure = 0,  // 0=不安全, 1=安全
                            has_expires = true,
                            expires_time = DateTime.Now.AddDays(30),
                            same_site = 0,
                            priority = 0
                        };

                        // 设置Cookie
                        bool result = cookieManager.SetCookie(JD_UNION_URL, cookieData);

                        if (result)
                        {
                            successCount++;
                            Console.WriteLine($"Cookie设置成功: {name}");
                        }
                    }
                }

                if (successCount > 0)
                {
                    UpdateStatus($"成功设置 {successCount} 个Cookie");
                    MessageBox.Show($"成功设置 {successCount} 个Cookie到京东联盟域名。\n建议刷新页面使Cookie生效。", 
                        "设置成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    
                    // 自动刷新页面
                    browser.Reload();
                }
                else
                {
                    MessageBox.Show("未能设置任何Cookie，请检查格式是否正确。\n格式示例：name1=value1; name2=value2", 
                        "设置失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"设置Cookie时出错：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 获取京东联盟域名的Cookie
        /// </summary>
        private void GetCookieFromJdUnion()
        {
            try
            {
                if (browser == null || !browser.IsValid)
                {
                    MessageBox.Show("浏览器未就绪，请稍后再试。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var cookieManager = (FBroSharpCookieManager)browser.GetRequestContext().GetCookieManager();
                if (cookieManager != null)
                {
                    // 使用回调方式获取Cookie
                    var visitor = new JsonCookieCollectorVisitor(this);
                    cookieManager.VisitUrlCookies(JD_UNION_URL, true, visitor);
                    UpdateStatus("正在获取Cookie...");
                }
                else
                {
                    MessageBox.Show("无法获取Cookie管理器", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"获取Cookie时出错：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 显示获取到的Cookie（JSON格式）
        /// </summary>
        public void ShowCookiesJson(string jsonCookies)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<string>(ShowCookiesJson), jsonCookies);
                return;
            }

            if (string.IsNullOrEmpty(jsonCookies) || jsonCookies == "[]")
            {
                MessageBox.Show("未获取到任何Cookie，请先登录京东联盟。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                // 转换为简单的 name=value 格式显示
                try
                {
                    var cookieArray = JArray.Parse(jsonCookies);
                    var sb = new StringBuilder();
                    foreach (var cookie in cookieArray)
                    {
                        sb.Append($"{cookie["name"]}={cookie["value"]}; ");
                    }
                    string cookieString = sb.ToString().TrimEnd(' ', ';');

                    using (var dialog = new CookieDisplayDialog("京东联盟Cookie", cookieString))
                    {
                        dialog.ShowDialog();
                    }
                }
                catch
                {
                    using (var dialog = new CookieDisplayDialog("京东联盟Cookie (JSON)", jsonCookies))
                    {
                        dialog.ShowDialog();
                    }
                }
            }
            UpdateStatus("Cookie获取完成");
        }

        /// <summary>
        /// 清除京东联盟的Cookie
        /// </summary>
        private void ClearJdUnionCookies()
        {
            try
            {
                if (browser == null || !browser.IsValid)
                {
                    MessageBox.Show("浏览器未就绪，请稍后再试。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var cookieManager = (FBroSharpCookieManager)browser.GetRequestContext().GetCookieManager();
                if (cookieManager != null)
                {
                    // 删除jd.com域名下的所有Cookie
                    cookieManager.DeleteCookies(JD_UNION_URL, "");
                    
                    UpdateStatus("Cookie已清除");
                    MessageBox.Show("京东联盟Cookie已清除，页面将自动刷新。", "清除成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    
                    // 刷新页面
                    browser.Reload();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"清除Cookie时出错：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region 状态栏更新

        /// <summary>
        /// 更新状态栏文本
        /// </summary>
        public void UpdateStatus(string message)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<string>(UpdateStatus), message);
                return;
            }
            toolStripStatusLabel1.Text = message;
        }

        #endregion

        #region 浏览器相关

        private void CreateBrowser()
        {
            FBroSharpWindowsInfo windowsInfo = new FBroSharpWindowsInfo
            {
                parent_window = browserPanel.Handle,
                x = 0,
                y = 0,
                width = browserPanel.Width,
                height = browserPanel.Height,
                window_name = "京东联盟"
            };

            BrowserEvent browserEvent = new BrowserEvent(this);

            if (FBroSharpControl.CreatBrowser(
                JD_UNION_URL,
                windowsInfo,
                default,
                default,
                default,
                browserEvent,
                default,
                "jd_union"))
            {
                Console.WriteLine("浏览器创建成功");
            }
        }

        public void SetBrowser(IFBroSharpBrowser b)
        {
            browser = b;
        }

        private async Task StartHttpServer()
        {
            try
            {
                httpListener = new HttpListener();
                httpListener.Prefixes.Add($"http://{SERVER_HOST}:{SERVER_PORT}/");
                httpListener.Start();
                serverRunning = true;
                Console.WriteLine($"✅ HTTP服务器启动成功: http://{SERVER_HOST}:{SERVER_PORT}");

                _ = Task.Run(async () =>
                {
                    while (serverRunning)
                    {
                        try
                        {
                            var context = await httpListener.GetContextAsync();
                            _ = ProcessRequest(context);
                        }
                        catch (Exception ex)
                        {
                            if (serverRunning)
                                Console.WriteLine($"请求处理错误: {ex.Message}");
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"HTTP服务器启动失败: {ex.Message}", "错误");
            }
        }

        private async Task ProcessRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            
            response.Headers.Add("Access-Control-Allow-Origin", "*");
            response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            response.Headers.Add("Access-Control-Allow-Headers", "Content-Type");
            response.ContentType = "application/json; charset=utf-8";

            string responseString = "";

            try
            {
                if (request.HttpMethod == "OPTIONS")
                {
                    response.StatusCode = 200;
                }
                else if (request.Url.AbsolutePath == "/convert" && request.HttpMethod == "POST")
                {
                    using (var reader = new StreamReader(request.InputStream, Encoding.UTF8))
                    {
                        string body = await reader.ReadToEndAsync();
                        var json = JObject.Parse(body);
                        string materialUrl = json["url"]?.ToString();

                        if (string.IsNullOrEmpty(materialUrl))
                        {
                            responseString = JsonConvert.SerializeObject(new { success = false, message = "缺少url参数" });
                        }
                        else
                        {
                            var result = await ConvertLink(materialUrl);
                            responseString = result;
                        }
                    }
                }
                else if (request.Url.AbsolutePath == "/convert" && request.HttpMethod == "GET")
                {
                    string materialUrl = request.QueryString["url"];
                    Console.WriteLine($"materialUrl：{materialUrl}");
                    if (string.IsNullOrEmpty(materialUrl))
                    {
                        responseString = JsonConvert.SerializeObject(new { success = false, message = "缺少url参数" });
                    }
                    else
                    {
                        var result = await ConvertLink(materialUrl);
                        responseString = result;
                    }
                }
                else if (request.Url.AbsolutePath == "/status")
                {
                    responseString = JsonConvert.SerializeObject(new { 
                        success = true, 
                        browserReady = browser != null,
                        serverPort = SERVER_PORT
                    });
                }
                else
                {
                    responseString = JsonConvert.SerializeObject(new { 
                        success = true, 
                        message = "京东联盟转链服务",
                        endpoints = new[] {
                            "POST /convert - body: {\"url\": \"商品链接\"}",
                            "GET /convert?url=商品链接",
                            "GET /status"
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                responseString = JsonConvert.SerializeObject(new { success = false, message = ex.Message });
            }

            byte[] buffer = Encoding.UTF8.GetBytes(responseString);
            response.ContentLength64 = buffer.Length;
            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
            response.Close();
        }

        private Task<string> ConvertLink(string materialUrl)
        {
            var tcs = new TaskCompletionSource<string>();

            if (browser == null)
            {
                tcs.SetResult(JsonConvert.SerializeObject(new { success = false, message = "浏览器未就绪，请先登录京东联盟" }));
                return tcs.Task;
            }

            string bodyParam = JsonConvert.SerializeObject(new
            {
                funName = "getSuperClickUrl",
                param = new
                {
                    partialSuccess = 1,
                    materialInfo = materialUrl,
                    ext1 = "618|pc|"
                },
                clientPageId = "jingfen_pc"
            });

            // 转义 bodyParam 用于 JS 字符串
            string escapedBodyParam = bodyParam.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "").Replace("\n", "");

            string requestId = Guid.NewGuid().ToString("N");
            string jsCode = $@"
(async function() {{
    try {{
        const timestamp = Date.now();
        // uuid = 13位时间戳 + 9位随机数
        const uuid = timestamp + '' + Math.random().toString().slice(2, 11);
        
        // 获取 x-api-eid-token
        let eidToken = '';
        if (window.jdtRiskContext && window.jdtRiskContext.deviceInfo && window.jdtRiskContext.deviceInfo.jsToken) {{
            eidToken = window.jdtRiskContext.deviceInfo.jsToken;
        }}
        
        // body 对象
        const bodyObj = {escapedBodyParam};
        const bodyStr = JSON.stringify(bodyObj);
        
        // 生成 h5st 签名 - appId 必须是 '586ae'
        let h5st = '';
        if (window.ParamsSign) {{
            const instance = new window.ParamsSign({{ appId: '586ae' }});
            const signParams = {{
                functionId: 'ConvertSuperLink',
                appid: 'unionpc',
                body: bodyStr
            }};
            const signResult = instance.signSync(signParams);
            h5st = signResult.h5st || '';
        }}
        
        // 构建完整 URL - h5st 不能被 URL 编码
        let apiUrl = 'https://api.m.jd.com/api?functionId=ConvertSuperLink&appid=unionpc&_=' + timestamp + '&loginType=3&uuid=' + uuid;
        if (eidToken) apiUrl += '&x-api-eid-token=' + encodeURIComponent(eidToken);
        if (h5st) apiUrl += '&h5st=' + h5st;  // h5st 不编码
        
        const response = await fetch(apiUrl, {{
            method: 'POST',
            headers: {{
                'accept': 'application/json, text/plain, */*',
                'content-type': 'application/x-www-form-urlencoded',
                'x-referer-page': window.location.href,
                'x-rp-client': 'h5_1.0.0'
            }},
            body: 'body=' + encodeURIComponent(bodyStr),
            credentials: 'include'
        }});
        
        const data = await response.json();
        window['__result_{requestId}'] = JSON.stringify({{ success: true, data: data }});
    }} catch (error) {{
        window['__result_{requestId}'] = JSON.stringify({{ success: false, message: error.message }});
    }}
}})();
";

            string getResultJs = $"window['__result_{requestId}'] || ''";

            this.BeginInvoke(new Action(async () =>
            {
                try
                {
                    var frame = browser.GetMainFrame();
                    if (frame == null)
                    {
                        tcs.TrySetResult(JsonConvert.SerializeObject(new { success = false, message = "无法获取浏览器Frame" }));
                        return;
                    }

                    frame.ExecuteJavaScript(jsCode, "", 0);

                    string result = null;
                    
                    for (int i = 0; i < 60; i++)
                    {
                        await Task.Delay(500);
                        
                        result = ExecuteJsWithReturn(frame, getResultJs, 5000);
                        
                        if (!string.IsNullOrEmpty(result) && result != "null" && result != "undefined" && result != "\"\"" && result != "无值")
                        {
                            if (result.StartsWith("\"") && result.EndsWith("\""))
                            {
                                result = result.Substring(1, result.Length - 2);
                                result = result.Replace("\\\"", "\"").Replace("\\\\", "\\");
                            }
                            break;
                        }
                        result = null;
                    }
                    Console.WriteLine($"result：{result}");
                    if (!string.IsNullOrEmpty(result))
                    {
                        tcs.TrySetResult(result);
                    }
                    else
                    {
                        tcs.TrySetResult(JsonConvert.SerializeObject(new { success = false, message = "请求超时或未获取到结果" }));
                    }

                    frame.ExecuteJavaScript($"delete window['__result_{requestId}'];", "", 0);
                }
                catch (Exception ex)
                {
                    tcs.TrySetResult(JsonConvert.SerializeObject(new { success = false, message = ex.Message }));
                }
            }));

            return tcs.Task;
        }

        private string ExecuteJsWithReturn(IFBroSharpFrame frame, string jsCode, int timeoutMs = 10000)
        {
            var callback = new FBroSharpJsCallbackSyn();
            
            frame.ExecuteJavaScriptToHasReturn(jsCode, default, default, callback);

            if (callback.help != null && callback.help.IsValid)
            {
                callback.help.WaitEvent(timeoutMs);

                if (callback.help.HavStringData())
                {
                    string result = callback.help.GetStringData();
                    callback.help.ClearData();
                    return result;
                }
            }
            return null;
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            if (browser != null && browser.IsValid)
            {
                browser.MoveWindow(0, 0, browserPanel.Width, browserPanel.Height, true);
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            serverRunning = false;
            httpListener?.Stop();
            httpListener?.Close();
            
            if (browser != null)
            {
                browser.CloseBrowser(true, true);
                FBroSharpInitControl.Shutdown(true);
            }
        }

        #endregion
    }


    #region 辅助类

    /// <summary>
    /// 同步 JavaScript 回调类
    /// </summary>
    public class FBroSharpJsCallbackSyn : FBroSharpJsCallback
    {
        public FBroSharpSynHelp help;
        
        public FBroSharpJsCallbackSyn()
        {
            help = new FBroSharpSynHelp();
        }

        public override void Callback(FBroSharpJSRequestType type, IFBroSharpValue data, string error)
        {
            if (help != null && help.IsValid)
            {
                switch (type)
                {
                    case FBroSharpJSRequestType.VALUE_ISVALID:
                        help.SetStringData(error);
                        break;
                    case FBroSharpJSRequestType.VALUE_NULL:
                        help.SetStringData("无值");
                        break;
                    case FBroSharpJSRequestType.VALUE_INT:
                        help.SetIntData(data.GetInt());
                        break;
                    case FBroSharpJSRequestType.VALUE_STRING:
                        help.SetStringData(data.GetString());
                        break;
                    case FBroSharpJSRequestType.VALUE_BOOL:
                        help.SetBoolData(data.GetBool());
                        break;
                    case FBroSharpJSRequestType.VALUE_DOUBLE:
                        help.SetDoubleData(data.GetDouble());
                        break;
                    case FBroSharpJSRequestType.VALUE_OBJECT:
                    case FBroSharpJSRequestType.VALUE_ARRAY:
                    case FBroSharpJSRequestType.VALUE_DATA_STRING:
                        help.SetStringData(data.GetString());
                        break;
                    default:
                        help.SetStringData(data?.GetString() ?? "");
                        break;
                }
                help.StopEvent();
            }
        }
    }

    /// <summary>
    /// 浏览器事件处理器
    /// </summary>
    public class BrowserEvent : FBroSharpBrowserEvent
    {
        private MainForm mainForm;

        public BrowserEvent(MainForm form)
        {
            mainForm = form;
        }

        public override void OnAfterCreated(IFBroSharpBrowser browser, IFBroSharpDictionaryValue extrainfo)
        {
            Console.WriteLine($"浏览器创建完成，ID：{browser.GetIdentifier()}");
            mainForm.SetBrowser(browser);
            mainForm.UpdateStatus("浏览器已就绪");
        }

        public override void OnTitleChange(IFBroSharpBrowser browser, string title)
        {
            mainForm.BeginInvoke(new Action(() =>
            {
                mainForm.Text = $"京东联盟转链工具 - {title}";
            }));
        }

        public override void OnAddressChange(IFBroSharpBrowser browser, IFBroSharpFrame frame, string url)
        {
            if (frame.IsMain())
            {
                Console.WriteLine($"URL: {url}");
                mainForm.UpdateStatus($"当前页面: {url}");
            }
        }

        public override void OnLoadEnd(IFBroSharpBrowser browser, IFBroSharpFrame frame, int httpStatusCode)
        {
            if (frame.IsMain())
            {
                Console.WriteLine($"页面加载完成: {frame.GetURL()} (HTTP {httpStatusCode})");
                mainForm.UpdateStatus("页面加载完成");
            }
        }

        public override bool OnBeforePopup(IFBroSharpBrowser browser, IFBroSharpFrame frame, string target_url, 
            string target_frame_name, FBroSharpWindowOpenDisposition target_disposition, bool user_gesture, 
            FBroSharpPopupfeatures popupFeatures, ref FBroSharpWindowsInfo windowInfo, 
            ref FBroSharpBrowserSetting settings, ref bool no_javascript_access, IFBroSharpUseExtraData user_settings)
        {
            frame.LoadURL(target_url);
            return true;
        }
    }

    /// <summary>
    /// JSON格式的Cookie收集访问器
    /// 用于将Cookie转换为JSON数组格式返回
    /// </summary>
    public class JsonCookieCollectorVisitor : FBroSharpCookieVisitor
    {
        private MainForm mainForm;
        private List<object> cookieList;
        public FBroSharpSynHelp Help { get; private set; }
        public int CookieCount { get; private set; }

        public JsonCookieCollectorVisitor(MainForm form)
        {
            mainForm = form;
            Help = new FBroSharpSynHelp();
            cookieList = new List<object>();
            CookieCount = 0;
        }

        public override bool Visit(FBroSharpCookieData cookie, int count, int total, out bool deleteCookie)
        {
            Console.WriteLine($"[Cookie] name: {cookie.name}, value: {cookie.value}, domain: {cookie.domain}, 当前: {count + 1}, 合计: {total}");

            // 生成Cookie JSON对象
            var cookieJson = new
            {
                name = cookie.name,
                value = cookie.value,
                domain = cookie.domain,
                path = cookie.path,
                httponly = cookie.httponly,
                secure = cookie.secure,
                has_expires = cookie.has_expires,
                expires_time = cookie.has_expires ? cookie.expires_time.ToString("yyyy-MM-dd HH:mm:ss") : null
            };

            cookieList.Add(cookieJson);
            CookieCount++;

            // 不删除当前Cookie
            deleteCookie = false;

            // 如果是最后一个Cookie，序列化为JSON并显示
            if (count + 1 == total)
            {
                string finalJsonArray = JsonConvert.SerializeObject(cookieList, Formatting.Indented);
                Console.WriteLine($"[Cookie] JSON: {finalJsonArray}");

                // 通知主窗体显示Cookie
                mainForm.ShowCookiesJson(finalJsonArray);

                Help.SetStringData(finalJsonArray);
                Help.StopEvent();
            }

            // 返回true继续访问
            return true;
        }
    }

    #endregion

    #region Cookie对话框

    /// <summary>
    /// Cookie输入对话框
    /// </summary>
    public class CookieInputDialog : Form
    {
        private TextBox txtCookie;
        private Button btnOK;
        private Button btnCancel;
        private Label lblPrompt;

        public string CookieText => txtCookie.Text;

        public CookieInputDialog(string title, string prompt)
        {
            this.Text = title;
            this.Size = new System.Drawing.Size(500, 200);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            lblPrompt = new Label
            {
                Text = prompt,
                Location = new System.Drawing.Point(12, 15),
                Size = new System.Drawing.Size(460, 20),
                AutoSize = false
            };

            txtCookie = new TextBox
            {
                Location = new System.Drawing.Point(12, 40),
                Size = new System.Drawing.Size(460, 60),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical
            };

            btnOK = new Button
            {
                Text = "确定",
                DialogResult = DialogResult.OK,
                Location = new System.Drawing.Point(316, 120),
                Size = new System.Drawing.Size(75, 25)
            };

            btnCancel = new Button
            {
                Text = "取消",
                DialogResult = DialogResult.Cancel,
                Location = new System.Drawing.Point(397, 120),
                Size = new System.Drawing.Size(75, 25)
            };

            this.Controls.AddRange(new Control[] { lblPrompt, txtCookie, btnOK, btnCancel });
            this.AcceptButton = btnOK;
            this.CancelButton = btnCancel;
        }
    }

    /// <summary>
    /// Cookie显示对话框
    /// </summary>
    public class CookieDisplayDialog : Form
    {
        private TextBox txtCookie;
        private Button btnCopy;
        private Button btnClose;

        public CookieDisplayDialog(string title, string cookieText)
        {
            this.Text = title;
            this.Size = new System.Drawing.Size(600, 350);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimizeBox = false;

            txtCookie = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 250,
                Multiline = true,
                ScrollBars = ScrollBars.Both,
                Text = cookieText,
                ReadOnly = true,
                Font = new System.Drawing.Font("Consolas", 9F)
            };

            var buttonPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 45
            };

            btnCopy = new Button
            {
                Text = "复制到剪贴板",
                Location = new System.Drawing.Point(380, 10),
                Size = new System.Drawing.Size(100, 25)
            };
            btnCopy.Click += (s, e) =>
            {
                Clipboard.SetText(cookieText);
                MessageBox.Show("Cookie已复制到剪贴板", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            btnClose = new Button
            {
                Text = "关闭",
                DialogResult = DialogResult.Cancel,
                Location = new System.Drawing.Point(490, 10),
                Size = new System.Drawing.Size(75, 25)
            };

            buttonPanel.Controls.AddRange(new Control[] { btnCopy, btnClose });
            this.Controls.AddRange(new Control[] { txtCookie, buttonPanel });
            this.CancelButton = btnClose;
        }
    }

    #endregion
}
