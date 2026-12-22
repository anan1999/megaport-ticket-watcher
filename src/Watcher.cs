using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

internal sealed class Watcher : Form {
    static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Megaport24353");
    static readonly string Key = Path.Combine(Home,"gmail.dpapi");
    static DateTime Now {get{return DateTime.UtcNow.AddHours(8);}}
    static string Stamp {get{return Now.ToString("yyyy/MM/dd HH:mm:ss");}}
    static void Log(string value) {
        try { File.AppendAllText(Path.Combine(Home,"watch.log"),Stamp+"  "+value+Environment.NewLine,Encoding.UTF8); } catch(IOException) {}
    }
    WebView2 view;
    readonly Panel browserHost = new Panel();
    readonly Button repair = new Button();
    bool needsRepair, rebuilding, closing;
    long requestId;
    ulong inspecting;
    readonly Timer timer = new Timer {Interval=125};
    readonly ComboBox interval = new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList};
    readonly PollSchedule schedule;
    readonly ReleaseFilter releases = new ReleaseFilter();
    const string NormalTitle="大港開唱 2027  |  拓元一般預售票";
    static readonly string IntervalFile = Path.Combine(Home,"interval.txt");
    static readonly string PauseFile = Path.Combine(Home,"paused.flag");
    readonly TextBox user = new TextBox(), secret = new TextBox();
    readonly Label status = new Label(), mail = new Label(), clock = new Label();
    readonly Button enable = new Button(), pause = new Button();
    readonly CheckBox save = new CheckBox();
    readonly string js;
    bool ready, busy, stopped, checkingMail, sending, notified, paused;
    string account="", pass="", lastReport="", detectedAt="";
    ulong navigation;
    int checks;
    Color teal = Color.FromArgb(0,102,92), warn=Color.FromArgb(159,64,16);
    void Put(Control c, string text, int x,int y,int w,int h) {
        c.Text=text; c.SetBounds(x,y,w,h); Controls.Add(c);
        if(c is Label) ((Label)c).TextAlign=ContentAlignment.MiddleLeft;
        if(c is Button) { c.Cursor=Cursors.Hand; c.BackColor=Color.White; ((Button)c).FlatStyle=FlatStyle.Flat; }
    }
    Watcher() {
        Directory.CreateDirectory(Home);
        using(StreamReader reader=new StreamReader(typeof(Watcher).Assembly.GetManifestResourceStream("Check.js"))) js=reader.ReadToEnd();
        Text=NormalTitle;
        Font=new Font("Microsoft JhengHei UI",10F);
        BackColor=Color.FromArgb(245,248,248); ForeColor=Color.FromArgb(23,47,53);
        ClientSize=new Size(900,710); MinimumSize=new Size(910,540); StartPosition=FormStartPosition.CenterScreen;
        var title=new Label {Font=new Font(Font.FontFamily,16,FontStyle.Bold)};
        Put(title,"大港開唱 2027   /   一般預售票",20,12,363,39);
        int saved=60;
        try{if(File.Exists(IntervalFile)) Int32.TryParse(File.ReadAllText(IntervalFile),out saved);}catch(IOException){}
        schedule=new PollSchedule(saved);
        Put(new Label(),"間隔",390,16,48,30);
        Put(interval,"",437,18,84,29);
        foreach(int seconds in PollSchedule.Choices) interval.Items.Add(seconds+" 秒");
        interval.SelectedIndex=Array.IndexOf(PollSchedule.Choices,schedule.Seconds);
        interval.SelectedIndexChanged+=(s,e)=>{
            schedule.Change(PollSchedule.Choices[interval.SelectedIndex]);
            try{File.WriteAllText(IntervalFile,schedule.Seconds.ToString());}
            catch(Exception){MessageBox.Show("這次查票間隔已更新，但無法保存到下次啟動。");}
            Log("interval "+schedule.Seconds+"s");
        };
        Put(clock,"正在啟動…",536,17,222,30);
        Put(pause,"暫停查票",763,14,116,34); pause.Enabled=false;
        status.Font=new Font(Font.FontFamily,11,FontStyle.Bold);
        Put(status,"正在啟動拓元票區…",20,56,735,35);
        Put(repair,"修復票頁",763,56,116,34);repair.Visible=false;
        repair.Click+=(s,e)=>{
            if(!needsRepair || paused || stopped || busy || rebuilding) return;
            repair.Visible=false;schedule.RepairSoon(Now);Tick();
        };
        Put(new Label(),"Gmail 寄給自己",20,103,127,28);
        Put(user,"",149,104,249,28);
        Put(new Label(),"應用程式密碼",414,103,112,28);
        secret.UseSystemPasswordChar=true; secret.MaxLength=32;
        Put(secret,"",526,104,191,28);
        Put(enable,"驗證並啟用寄信",730,100,149,35); enable.BackColor=teal; enable.ForeColor=Color.White;
        Put(save,"在此 Windows 帳戶加密儲存",20,140,261,29);
        var link=new LinkLabel(); Put(link,"建立 Google 應用程式密碼",294,141,244,27); link.LinkColor=teal;
        link.LinkClicked+=(s,e)=>Open("https://myaccount.google.com/apppasswords");
        var open=new LinkLabel(); Put(open,"開啟拓元購票頁 ↗",730,141,161,27); open.LinkColor=teal;
        open.LinkClicked+=(s,e)=>Open(Tickets.Url);
        Put(mail,"尚未啟用寄信。請填入 16 位應用程式密碼，驗證不會寄出測試信。",20,172,860,33); mail.ForeColor=warn;
        browserHost.SetBounds(0,214,900,496);
        browserHost.Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Right|AnchorStyles.Bottom;
        Controls.Add(browserHost);
        pause.Click+=(s,e)=>{
            if(stopped){RestartMonitoring();return;}
            if(!paused){ PauseChecks(false); return; }
            try { File.Delete(PauseFile); }
            catch {ShowStatus("無法移除本機暫停標記，仍維持暫停。",false);return;}
            paused=false;pause.Text="暫停查票";repair.Visible=needsRepair;
            ShowStatus("準備查詢票況…",true);Log("resumed");Tick();
        };
        enable.Click+=async(s,e)=>await Configure();
        secret.KeyDown+=async(s,e)=>{if(e.KeyCode==Keys.Enter && enable.Enabled){e.SuppressKeyPress=true;await Configure();}};
        timer.Tick+=(s,e)=>Tick();
        Shown+=async(s,e)=>await Init();
        FormClosing+=(s,e)=>{if(sending && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;return;}closing=true;timer.Stop(); Log("closed");};
    }
    void Open(string url){try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch{MessageBox.Show(url);}}
    void ShowStatus(string text,bool ok) {status.ForeColor=ok?teal:warn;status.Text=text;}
    void UpdateRestartButton(){
        if(!stopped || lastReport=="") return;
        pause.Text="重新監控";
        pause.BackColor=teal;pause.ForeColor=Color.White;
        pause.Enabled=!sending && !checkingMail && Now<new DateTime(2027,3,22);
    }
    void RestartMonitoring(){
        if(!stopped || sending || checkingMail || paused || lastReport=="" || Now>=new DateTime(2027,3,22)) return;
        stopped=false;notified=false;lastReport="";detectedAt="";checks=0;
        Text=NormalTitle;pause.Text="暫停查票";pause.BackColor=Color.White;pause.ForeColor=ForeColor;
        enable.Text=pass==""?"驗證並啟用寄信":"停用並清除設定";
        Fields(pass=="");enable.Enabled=true;
        mail.ForeColor=pass==""?warn:teal;
        mail.Text=pass==""?"尚未啟用寄信，請驗證 Gmail。":"Gmail 已驗證。下次釋票時會再寄一封通知。";
        ShowStatus("已重新監控，等待下一次釋票。",true);
        Log("monitoring restarted");timer.Start();Tick();
    }
    void PauseChecks(bool limited,bool challenge=false){
        paused=true;pause.Text="繼續查票";clock.Text="已暫停";repair.Visible=false;
        if(limited) interval.SelectedIndex=Array.IndexOf(PollSchedule.Choices,60);
        string message=limited?"拓元已暫停存取。請等網站恢復正常後再按「繼續查票」。":"查票已暫停。";
        if(challenge) message="拓元要求驗證或正在排隊。請查看票頁，完成後再按「繼續查票」。";
        string reason=challenge?"challenge":limited?"limited":"manual";
        try {File.WriteAllText(PauseFile,reason);}
        catch {message+=" 無法儲存暫停狀態。";}
        ShowStatus(message,false);Log("paused "+reason);
    }
    void Fields(bool on) {user.Enabled=secret.Enabled=save.Enabled=on;}
    async Task Configure(bool restoring=false) {
        if(checkingMail || sending) return;
        if(pass!=""){
            pass=""; Fields(true); enable.Text="驗證並啟用寄信"; mail.ForeColor=warn;
            mail.Text="已停用寄信，請重新填入應用程式密碼。";
            try {File.Delete(Key);}catch{mail.Text="已停用本次寄信，但無法移除已儲存的設定。";}
            return;
        }
        string a=user.Text.Trim(), p=Regex.Replace(secret.Text,@"\s","");
        if(!Regex.IsMatch(a,@"^[a-zA-Z0-9._+-]+@gmail\.com\z",RegexOptions.IgnoreCase) || !Regex.IsMatch(p,@"^[a-zA-Z0-9]{16}\z")){
            mail.Text="請確認 Gmail 地址和 16 位應用程式密碼，請勿使用 Google 帳號密碼。";return;
        }
        checkingMail=true; UpdateRestartButton();enable.Enabled=false; Fields(false); mail.Text="正在驗證 Gmail 登入…";
        try {
            await Task.Run(()=>Gmail.Connect(a,p,"",""));
            account=a; pass=p; secret.Clear(); enable.Text="停用並清除設定";
            mail.ForeColor=teal; mail.Text="Gmail 已驗證。僅在有票時寄一封，寄出即停止查票。";
            try {
                if(!restoring){
                    if(save.Checked) File.WriteAllBytes(Key,ProtectedData.Protect(Encoding.UTF8.GetBytes(a+"\n"+p),null,DataProtectionScope.CurrentUser));
                    else File.Delete(Key);
                }
            } catch {mail.Text="Gmail 已驗證，無法更新本機加密設定。";}
            Log("mail ready");
        }catch(Exception ex){ Fields(true);mail.ForeColor=warn; mail.Text="驗證失敗，"+ex.GetBaseException().Message;Log("mail verification failed"); }
        finally { checkingMail=false;enable.Enabled=true;UpdateRestartButton(); }
        if(pass!="" && stopped && !notified) await Alert();
    }
    async Task Init(){
        if(File.Exists(PauseFile)){
            string reason="limited";
            try {reason=File.ReadAllText(PauseFile).Trim();}catch(IOException){}
            PauseChecks(reason!="manual" && reason!="challenge",reason=="challenge");
        }
        Log("started interval "+schedule.Seconds+"s");
        ready=true;pause.Enabled=true;timer.Start();Tick();
        if(File.Exists(Key)) try {
            string[] parts=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(Key),null,DataProtectionScope.CurrentUser)).Split('\n');
            user.Text=parts[0];secret.Text=parts[1];save.Checked=true;await Configure(true);
        }catch{mail.Text="無法讀取加密設定，請重新輸入。";}
    }
    bool Current(WebView2 target,long id,ulong nav){
        return !closing && !IsDisposed && target==view && id==requestId && busy && navigation==nav;
    }
    async Task ReadPage(WebView2 target,long id,ulong nav){
        if(!Current(target,id,nav) || inspecting==nav) return;
        inspecting=nav;
        string report="unknown";
        try{
            for(int i=0;i<6;i++){
                await Task.Delay(i==0?600:1800);
                if(!Current(target,id,nav)) return;
                report=(await target.CoreWebView2.ExecuteScriptAsync(js)).Trim('"');
                if(!Current(target,id,nav)) return;
                if(report!="unknown" && report!="null" && report!="blank" && report!="?,?,?,?"){
                    Finish(report);return;
                }
            }
            if(report=="blank" || report=="null") FailPage("blank","票頁空白",true);
            else Finish("unknown");
        }catch(Exception ex){
            if(Current(target,id,nav)) FailPage("script "+ex.HResult,"讀取票頁失敗",true);
        }
    }
    void AttachBrowser(WebView2 target){
        var core=target.CoreWebView2;
        core.Settings.IsPasswordAutosaveEnabled=false;
        core.Settings.IsGeneralAutofillEnabled=false;
        core.NewWindowRequested+=(s,e)=>e.Handled=true;
        core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
        core.ProcessFailed+=(s,e)=>{
            if(target!=view || closing || IsDisposed) return;
            var kind=e.ProcessFailedKind;
            if(kind!=CoreWebView2ProcessFailedKind.BrowserProcessExited &&
               kind!=CoreWebView2ProcessFailedKind.RenderProcessExited &&
               kind!=CoreWebView2ProcessFailedKind.RenderProcessUnresponsive) return;
            if(needsRepair) return;
            FailPage("process "+kind,"內建瀏覽器無回應",true);
        };
        core.NavigationStarting+=(s,e)=>{
            if(target!=view || closing || paused || stopped || !busy){e.Cancel=true;return;}
            if(!e.Uri.Equals(Tickets.Url,StringComparison.Ordinal)){
                e.Cancel=true;
                if(e.IsRedirected) Finish("limited");
                return;
            }
            navigation=e.NavigationId;
        };
        core.DOMContentLoaded+=async(s,e)=>await ReadPage(target,requestId,e.NavigationId);
        core.NavigationCompleted+=async(s,e)=>{
            if(target!=view || closing || e.NavigationId!=navigation || !busy) return;
            if(PollSchedule.IsLimited(e.HttpStatusCode,"")){Finish("limited");return;}
            if(!e.IsSuccess){
                if(e.WebErrorStatus==CoreWebView2WebErrorStatus.OperationCanceled) return;
                FailPage("navigation "+e.WebErrorStatus,"票頁連線失敗",false);return;
            }
            await ReadPage(target,requestId,e.NavigationId);
        };
    }
    async Task BuildBrowser(){
        rebuilding=true;repair.Visible=false;
        bool recovery=needsRepair;
        clock.Text=recovery?"正在修復票頁…":"正在啟動票頁…";
        if(recovery) Log("rebuilding browser");
        try{
            var old=view;view=null;
            if(old!=null){browserHost.Controls.Remove(old);old.Dispose();}
            var target=new WebView2{Dock=DockStyle.Fill};
            view=target;browserHost.Controls.Add(target);
            Task init=InitializeView(target);
            if(await Task.WhenAny(init,Task.Delay(20000))!=init){
                view=null;target.Dispose();
                ObserveLateInit(init);
                throw new TimeoutException();
            }
            await init;
            if(closing || IsDisposed) return;
            AttachBrowser(target);needsRepair=false;
            if(recovery) Log("browser rebuilt");
        }catch(Exception ex){
            if(!closing && !IsDisposed) FailPage("init "+ex.HResult,"內建瀏覽器啟動失敗",true);
        }finally{rebuilding=false;}
    }
    async Task InitializeView(WebView2 target){
        var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Home,"Browser"));
        if(!closing && target==view) await target.EnsureCoreWebView2Async(env);
    }
    async void ObserveLateInit(Task init){
        try{await init;}catch(Exception ex){Log("late init "+ex.HResult);}
    }
    void FailPage(string reason,string message,bool rebuild){
        busy=false;requestId++;navigation=0;inspecting=0;
        needsRepair|=rebuild;
        if(closing || stopped || paused) return;
        int wait=schedule.BackOff(Now);
        Log("check "+checks+" "+reason+" backoff "+wait+"s");
        ShowStatus(Now.ToString("HH:mm:ss")+"    "+message+(needsRepair?"，下次查詢前會自動修復。":"，稍後自動重試。"),false);
        repair.Visible=needsRepair;
    }
    async void Tick(){
        if(!ready || stopped || closing || rebuilding) return;
        if(Now>=new DateTime(2027,3,22)){timer.Stop();stopped=true;pause.Enabled=false;repair.Visible=false;clock.Text="活動已結束";return;}
        if(busy && schedule.TimedOut(Now)){
            FailPage("timeout","票頁載入逾時（40 秒）",true);
            try{view.CoreWebView2.Stop();}catch(Exception ex){Log("stop "+ex.HResult);}
        }
        if(paused){clock.Text="已暫停";return;}
        if(!busy && Now>=schedule.Due) {
            if(needsRepair || view==null){
                await BuildBrowser();
                if(closing || stopped || paused || needsRepair || IsDisposed) return;
            }
            busy=true;requestId++;navigation=0;inspecting=0;schedule.Begin(Now);checks++;
            Log("request "+checks);
            ShowStatus("正在讀取拓元票區…",true);
            try{view.CoreWebView2.Navigate(Tickets.Url);}
            catch(Exception ex){FailPage("navigate "+ex.HResult,"無法開啟票頁",true);}
        }
        clock.Text=busy?"第 "+checks+" 次查詢中…":"已查 "+checks+" 次   ·   "+Math.Max(0,(int)Math.Ceiling((schedule.Due-Now).TotalSeconds))+" 秒後更新";
    }
    async void Finish(string report) {
        busy=false;
        if(stopped) return;
        if(PollSchedule.IsLimited(0,report)){PauseChecks(true);return;}
        if(report=="challenge"){PauseChecks(false,true);return;}
        if(paused) return;
        string fresh=releases.Next(report);
        string found=Tickets.Available(fresh);
        if(found=="" && Tickets.Available(report)=="" && report!="0,0,0,0"){
            FailPage("unknown","無法辨識票況，請查看下方網頁",false);
            return;
        }
        schedule.Success();
        Log("check "+checks+" "+(found!=""?"available "+fresh:report=="0,0,0,0"?"sold out":"already seen"));
        if(found!=""){
            stopped=true;timer.Stop();lastReport=fresh;detectedAt=Stamp;UpdateRestartButton();
            ShowStatus("有票！ "+found,true);clock.Text="已停止查票  ·  "+Now.ToString("HH:mm:ss");
            Text="有票了！大港開唱 2027";WindowState=FormWindowState.Normal;System.Media.SystemSounds.Exclamation.Play();
            if(pass!="") await Alert();
            else if(!checkingMail){mail.Text="尚未寄出。驗證 Gmail 可寄送這次結果，或按「重新監控」等下一輪。";mail.ForeColor=warn;}
        }else if(report=="0,0,0,0")ShowStatus(Now.ToString("HH:mm:ss")+"    四種一般預售票皆已售完",true);
        else ShowStatus(Now.ToString("HH:mm:ss")+"    仍顯示上輪票種，繼續等候新釋票。",true);
    }
    async Task Alert(){
        if(sending || notified || pass=="" || Tickets.Available(lastReport)=="") return;
        sending=true;UpdateRestartButton();enable.Enabled=false;mail.Text="有票，正在寄送 Gmail…";
        try {
            await Task.Run(()=>Gmail.Connect(account,pass,lastReport,detectedAt));
            notified=true;enable.Enabled=true;
            mail.Text="Gmail 已接受通知信。還沒買到嗎？按右上方「重新監控」等下一次釋票。";mail.ForeColor=teal;Log("mail accepted");
        }catch(Exception ex){
            mail.Text="寄送未確認，請先查寄件備份。可重新驗證後補寄。"+ex.GetBaseException().Message;
            mail.ForeColor=warn;Log("mail unconfirmed");pass="";Fields(true);enable.Text="驗證並補寄";enable.Enabled=true;
        }finally{sending=false;UpdateRestartButton();}
    }
    [STAThread] static void Main(){
        bool first;
        using(var guard=new System.Threading.Mutex(true,@"Local\MegaportTickets24353",out first)) {
            if(!first){MessageBox.Show("查票工具已開啟，請查看工作列。");return;}
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Watcher());
        }
    }
}
