using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Path=System.IO.Path;

class Desktop {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    static IntPtr Foreground(){
#if ISOLATED_TEST
        if(Environment.GetEnvironmentVariable("AG_TEST_PIN")=="1"){
            foreach(var proc in Process.GetProcessesByName("AGTestWindow"))
                using(proc)if(proc.MainWindowHandle!=IntPtr.Zero && proc.MainModule.FileName==Asset("AGTestWindow.exe"))return proc.MainWindowHandle;
            return IntPtr.Zero;
        }
#endif
        return GetForegroundWindow();
    }
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window,int command);
    static string Bin=AppDomain.CurrentDomain.BaseDirectory;
    static string Asset(string name){return Path.Combine(Bin,name);}
    static string Suffix=System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
#if ISOLATED_TEST
    static Desktop(){Suffix+="-isolated-test";}
#endif
    static EventWaitHandle wake, quit;
    Window w;
    Session s;
    StackPanel nav,body;
    TextBlock status,clock,stats;
    Button link,action;
    TextBox intention;
    Dictionary<string,TextBlock> answers=new Dictionary<string,TextBlock>();
    System.Media.SoundPlayer waves;
    bool playing;
    Forms.NotifyIcon tray;
    bool exit,preview;
    string page="home", warning="", denied="", notice="", lastPolicy="";
    long warningAt, lastTick, lastWrite, noticeUntil, lastSave;
    IntPtr lastWindow;
    DispatcherTimer timer=new DispatcherTimer();
    string T(string zh,string en){return s.english?en:zh;}
    static Brush Color(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
    static StackPanel Row(Panel p) {
        var row=new StackPanel{Orientation=Orientation.Horizontal};p.Children.Add(row);return row;
    }
    static TextBlock Text(Panel p,string value,double size=15,string color="#FFF7EE"){
        var text=new TextBlock{Text=value,FontSize=size,Foreground=Color(color),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,6)};
        p.Children.Add(text);return text;
    }
    static TextBox Input(Panel p,string value,int max=140,double width=0){
        var box=new TextBox{Text=value,MaxLength=max};
        if(width>0)box.Width=width;
        p.Children.Add(box);return box;
    }
    static Button Btn(Panel p,string title,Action click,bool active=false){
        var b=new Button{Content=title};
        if(active){b.Background=Color("#FFCA98");b.Foreground=Color("#211936");b.FontWeight=FontWeights.SemiBold;}
        b.Click+=delegate{click();};p.Children.Add(b);return b;
    }
    StackPanel Section(string title,string description){
        var p=new StackPanel{Margin=new Thickness(30,20,30,12),MaxWidth=850};
        body.Children.Add(p);
        Text(p,title,24).FontWeight=FontWeights.SemiBold;
        if(description!="")Text(p,description,14,"#C9C4E6");
        return p;
    }
    void Save(){
        if(preview)return;
        Files.Save("state.json",s);
        Files.Save("inbox.json",s.requests.Where(item=>item.answer=="").ToArray());
        lastSave=Files.Now;
        Publish();
    }
    void Publish(){
        var now=Files.Now;
        var policy=new {online=true,until=s.Until(now),sites=s.sites};
        string next=Files.Json(policy);
        if(lastPolicy!=next || now-lastWrite>=3500){
            if(lastPolicy!=next && File.Exists(Files.At("browser.ok")))File.Delete(Files.At("browser.ok"));
            Files.Save("policy.json",policy);
            lastPolicy=next;lastWrite=now;
        }
    }
    void Notify(string message){
        notice=message;noticeUntil=Files.Now+6000;
        status.Text=message;
        if(!preview && !w.IsActive)tray.ShowBalloonTip(4000,"Afterglow",message,Forms.ToolTipIcon.Info);
    }
    void Show(){
        w.Show(); if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;
        w.Activate();
    }
    void Render(string next){
        page=next;body.Children.Clear();nav.Children.Clear();answers.Clear();
        ((ScrollViewer)w.FindName("scroll")).ScrollToTop();
        clock=stats=null;intention=null;
        Btn(nav,T("专注","Focus"),()=>Render("home"),page=="home");
        Btn(nav,T("防护","Rules"),()=>Render("rules"),page=="rules");
        Btn(nav,T("助手","Agent"),()=>Render("agent"),page=="agent");
        Btn(nav,T("稍后","Later"),()=>Render("later"),page=="later");
        Btn(nav,T("记录","Log"),()=>Render("log"),page=="log");
        Btn(nav,T("EN","中文"),()=>{s.english=!s.english;Save();Menu();Render(next);});
        if(page=="home")Home();
        if(page=="rules")Rules();
        if(page=="agent")Agent();
        if(page=="log")History();
        if(page=="later")Later();
        if(page=="help")Help();
        if(page=="shield")Shield();
        Refresh();
    }
    void Home(){
        var hero=new Grid{Height=310,Background=new ImageBrush(new BitmapImage(new Uri(Asset("coast.png")))){Stretch=Stretch.Fill}};
        RenderOptions.SetBitmapScalingMode(hero,BitmapScalingMode.NearestNeighbor);
        body.Children.Add(hero);
        var center=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        hero.Children.Add(center);
        var modes=Row(center);modes.HorizontalAlignment=HorizontalAlignment.Center;
        foreach(string name in new[]{"focus","short","long"}){
            string label=name=="focus"?T("专注","Focus"):name=="short"?T("短休息","Short break"):T("长休息","Long break");
            Btn(modes,label,()=>{if(name!=s.mode && Confirm()){s.Change(name);Save();Render("home");}},s.mode==name);
        }
        clock=Text(center,"",96);clock.FontWeight=FontWeights.Medium;clock.HorizontalAlignment=HorizontalAlignment.Center;
        clock.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=24,ShadowDepth=3,Opacity=.55};
        var controls=Row(center);controls.HorizontalAlignment=HorizontalAlignment.Center;
        action=Btn(controls,"",Toggle,true);action.MinWidth=155;
        Btn(controls,T("重置","Reset"),()=>{if(Confirm()){s.Change(s.mode);Save();Render("home");}});
        Button sound=null;
        sound=Btn(controls,playing?T("关闭海浪","Mute waves"):T("海浪声","Ocean waves"),()=>{
            if(waves==null)waves=Ocean.Create();
            if(playing)waves.Stop();else waves.PlayLooping();
            playing=!playing;
            sound.Content=playing?T("关闭海浪","Mute waves"):T("海浪声","Ocean waves");
        });
        var p=Section(T("这轮想完成什么？","What will you finish?"),"");
        intention=Input(p,s.goal);
        intention.TextChanged+=delegate{s.goal=intention.Text.Trim();lastSave=0;};
        intention.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter && s.end==0)Toggle();};
        stats=Text(p,"",14,"#FECDA3");
        if(!s.guided){
            Text(p,T("先添加想避开的应用，再开始计时。关闭窗口后余晖仍在托盘工作。","Choose distractions, then start the timer. Closing this window keeps Afterglow in the tray."),14,"#CED0EB");
            var steps=Row(p);
            Btn(steps,T("设置防护","Choose apps"),()=>Render("rules"),true);
            Btn(steps,T("使用指南","Get started"),()=>Render("help"));
        }
    }
    bool Confirm(){
        return s.paused==0 && s.end==0 || MessageBox.Show(w,T("结束当前计时？未完成的时间不会计入记录。","Discard this unfinished session?"),"Afterglow",MessageBoxButton.YesNo)==MessageBoxResult.Yes;
    }
    void Toggle(){
        s.Toggle(Files.Now);Save();Refresh();
        if(s.end>0 && !s.apps.Any() && s.mode=="focus")Notify(T("计时已开始。还没有选择要限制的桌面应用。","Timer started. No desktop apps selected yet."));
    }
    void Rules(){
        var p=Section(T("防护与时间","Protection & timing"),T("专注或安静时段内，选中的应用会先提醒，5 秒后最小化。文件和进程保持打开。","Selected windows get a five-second warning and minimize during focus or quiet hours. Your work stays open."));
        Text(p,T("应用进程名 · 用逗号分隔，可省略 .exe","Process names · comma separated, .exe optional"));
        var apps=Input(p,String.Join(", ",s.apps),4096);
        var picker=new ComboBox{Height=31,Margin=new Thickness(0,0,10,12),Foreground=Brushes.Black};
        picker.Items.Add(T("从正在运行的窗口添加…","Add from running windows…"));
        var names=new SortedSet<string>();
        if(!preview)foreach(var proc in Process.GetProcesses()){
            using(proc)try{if(proc.MainWindowHandle!=IntPtr.Zero)names.Add(Session.List(proc.ProcessName,false).Single());}catch{}
        }
        foreach(var name in names)picker.Items.Add(name);
        picker.SelectedIndex=0;
        picker.SelectionChanged+=delegate{if(picker.SelectedIndex>0){apps.Text+=(apps.Text.Trim()==""?"":", ")+picker.SelectedItem;picker.SelectedIndex=0;}};
        p.Children.Add(picker);
        Text(p,T("网站域名 · 需要连接浏览器扩展","Website domains · requires a connected extension"));
        var sites=Input(p,String.Join(", ",s.sites),4096);sites.TextWrapping=TextWrapping.Wrap;sites.MaxHeight=100;sites.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        Text(p,T("专注 / 短休息 / 长休息（分钟）       应用每日共享额度（0 不限）","Focus / short / long in minutes        Shared daily app budget (0 for unlimited)"));
        var durations=Row(p);
        var a=Input(durations,s.focus.ToString(),3,80);var b=Input(durations,s.rest.ToString(),3,80);var c=Input(durations,s.longer.ToString(),3,80);
        var q=Input(durations,s.quota.ToString(),4,120);
        var hours=Row(p);
        var night=new CheckBox{Content=T("安静时段","Quiet hours"),IsChecked=s.nightly,Foreground=Brushes.White,Margin=new Thickness(0,14,20,0)};
        hours.Children.Add(night);
        var from=Input(hours,s.start,5,95);var to=Input(hours,s.stop,5,95);
        var run=new CheckBox{Content=T("登录 Windows 后启动并收起到托盘","Start in the tray at Windows sign-in"),IsChecked=Startup(false,false),Foreground=Brushes.White,Margin=new Thickness(0,4,0,18)};
        p.Children.Add(run);
        var buttons=Row(p);
        Btn(buttons,T("保存并应用","Save & apply"),()=>{
            try{
                var list=Session.List(apps.Text,false);var domains=Session.List(sites.Text,true);
                int f=Number(a,1,180),r=Number(b,1,90),l=Number(c,1,90),budget=Number(q,0,1440);
                if(!Session.TimeValid(from.Text)||!Session.TimeValid(to.Text)||from.Text==to.Text)throw new FormatException("HH:mm");
                if(f!=s.focus||r!=s.rest||l!=s.longer){if(!Confirm())return;s.Change(s.mode);}
                Startup(true,run.IsChecked==true);
                s.apps=list;s.sites=domains;s.guided=true;s.focus=f;s.rest=r;s.longer=l;s.quota=budget;
                s.nightly=night.IsChecked==true;s.start=from.Text;s.stop=to.Text;
                Save();Render("home");Notify(T("防护设置已保存","Rules saved"));
            }catch(FormatException ex){Notify(T("请检查进程名、域名或时长  ","Check name, domain or time  ")+ex.Message);}
        },true);
        Btn(buttons,T("连接浏览器","Connect browser"),()=>Render("help"));
    }
    static int Number(TextBox box,int min,int max){
        int value;if(!int.TryParse(box.Text,out value)||value<min||value>max)throw new FormatException(min+"–"+max);return value;
    }
    static bool Startup(bool write,bool enabled){
#if ISOLATED_TEST
        return false;
#else
        using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",write)){
            if(!write)return key!=null && key.GetValue("Afterglow")!=null;
            if(enabled)key.SetValue("Afterglow","\""+Asset("Afterglow.exe")+"\" --tray");
            else key.DeleteValue("Afterglow",false);
            return enabled;
        }
#endif
    }
    void Agent(){
        bool paired=File.Exists(Files.At("assistant.xml"));
        var p=Section(T("向助手申请时间","Ask for more time"),paired?
            T("已配对。提交后请让你的助手读取申请。只有签名批准才会放行。","Paired. Ask your agent to check the inbox. Only signed approvals grant access."):
            T("还没有配对。请让 Personal Agent 按仓库中的配对指南连接。申请会保存在本机。","Not paired. Ask your agent to follow the pairing guide. Requests stay on this computer."));
        if(s.apps.Any()){
            var row=Row(p);
            var target=new ComboBox{ItemsSource=s.apps,Width=220,Height=36,SelectedIndex=Math.Max(0,Array.IndexOf(s.apps,denied)),Margin=new Thickness(0,0,12,5)};
            row.Children.Add(target);
            var amount=Input(row,"10",2,70);Text(row,T("分钟 · 1 至 60","min · 1 to 60"));
            Text(p,T("说明需要使用它的原因","What do you need it for?"));
            var reason=Input(p,"",400);
            Btn(p,T("提交到助手收件箱","Submit request"),()=>{
                int minutes;
                if(!int.TryParse(amount.Text,out minutes)||minutes<1||minutes>60||reason.Text.Trim()==""){Notify(T("请填入理由和 1 至 60 分钟","Enter a reason and 1–60 minutes"));return;}
                s.requests.Insert(0,new Entry{text=reason.Text.Trim(),target=(string)target.SelectedItem,minutes=minutes});
                Save();Render("agent");Notify(T("已保存。请让助手查看收件箱。","Saved. Ask your agent to check the inbox."));
            },true);
        } else Btn(p,T("先添加受限应用","Choose apps first"),()=>Render("rules"),true);
        foreach(var item in s.requests.Take(50)){
            Text(p,When(item)+"   "+item.target+" · "+item.minutes+" min",14,"#FFCD9A");
            Text(p,item.text);
            answers[item.id]=Text(p,item.answer==""?T("等待处理","Awaiting review"):item.answer,15,"#C6C3E8");
            if(item.answer=="")Btn(p,T("撤回","Withdraw"),()=>{if(item.answer==""){s.requests.Remove(item);Save();}Render("agent");});
        }
    }
    string When(Entry e){return DateTimeOffset.FromUnixTimeMilliseconds(e.at).LocalDateTime.ToString("MM-dd  HH:mm");}
    void Later(){
        var p=Section(T("稍后再看","Later"),T("先记下想法或网址，休息时再回来。","Save a thought or a URL and return on your break."));
        var input=Input(p,"",2000);
        Action add=()=>{if(input.Text.Trim()=="")return;s.later.Insert(0,new Entry{text=input.Text.Trim()});Save();Render("later");};
        input.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter)add();};
        Btn(p,T("保存","Save"),add,true);
        foreach(var item in s.later){
            Text(p,When(item),13,"#FFCD9A");Text(p,item.text);
            var row=Row(p);Uri uri;
            if(Uri.TryCreate(item.text,UriKind.Absolute,out uri) && (uri.Scheme=="https" || uri.Scheme=="http") && uri.UserInfo=="")
                Btn(row,T("打开","Open"),()=>{if(s.Until(Files.Now)>0)Notify(T("休息时再打开","Open on your break"));else Process.Start(uri.AbsoluteUri);});
            Btn(row,T("完成并移除","Done"),()=>{s.later.Remove(item);Save();Render("later");});
        }
    }
    void History(){
        var p=Section(T("最近 7 天","Last seven days"),T("只统计已完成的专注。按本地时间跨日结算。","Completed focus sessions, grouped by local date."));
        for(int i=0;i<7;i++){
            var date=DateTime.Today.AddDays(-i);
            var entries=s.log.Where(x=>DateTimeOffset.FromUnixTimeMilliseconds(x.at).LocalDateTime.Date==date);
            var row=Row(p);
            Text(row,date.ToString("MM-dd")+"     ",15,"#C9C4EA");
            row.Children.Add(new Border{Width=Math.Max(2,Math.Min(385,entries.Sum(x=>x.minutes)*2)),Height=9,CornerRadius=new CornerRadius(4),Background=Color("#FFBF91")});
            Text(row,"   "+entries.Sum(x=>x.minutes)+" min");
        }
        if(!s.log.Any())Text(p,T("完成第一轮后，这里会显示目标和用时。","Finish your first session to see your activity here."));
        foreach(var e in s.log.Take(100))Text(p,When(e)+"    "+e.minutes+" min    "+e.text);
    }
    void Help(){
        var p=Section(T("开始使用","Get started"),T("桌面客户端可以独立运行。点击右上角关闭后，从系统托盘重新打开。","The desktop client works on its own. Reopen it from the tray after closing the window."));
        Text(p,T("1   选择要避开的应用","1   Choose distracting apps"),19,"#FFD2A4");
        Text(p,T("打开防护，从正在运行的窗口选择应用，保存后开始专注。休息或暂停不会取消安静时段和已用完的额度。","Pick running apps in Rules, save, then start focus. Breaks and pauses still respect quiet hours and spent budgets."));
        Btn(p,T("编辑防护","Edit rules"),()=>Render("rules"));
        Text(p,T("2   连接网站防护","2   Connect website protection"),19,"#FFD2A4");
        Text(p,T("在 Chrome 或 Edge 的扩展管理页开启开发者模式，选择「加载已解压的扩展程序」，选取下面打开的文件夹。刷新扩展后检查底部连接状态。","Enable Developer mode on Chrome or Edge’s extensions page. Choose Load unpacked and select this folder. Reload the extension and check the footer."));
        Btn(p,T("打开扩展文件夹","Open extension folder"),()=>{string dir=Asset("Extension");if(Directory.Exists(dir))Process.Start("explorer.exe","\""+dir+"\"");else Notify(T("请让助手安装可选网站防护","Ask your agent to install the browser add-on"));});
        Text(p,T("3   助手与数据","3   Agent and data"),19,"#FFD2A4");
        Text(p,T("让助手按项目 README 完成配对。申请和便签只保存在本机。托盘右键菜单可以暂停计时或退出程序。","Follow the README to pair your agent. Requests and notes are local. Right-click the tray icon to pause or quit."));
        Btn(p,T("打开数据目录","Open data folder"),()=>Process.Start("explorer.exe","\""+Files.Root+"\""));
    }
    void Shield(){
        var p=Section(T("先放一放   ·   ","Take a moment   ·   ")+denied,
            T("窗口已请求最小化，你的内容仍在原应用里。","The window was asked to minimize. Your work stays in the app."));
        Text(p,s.Night(DateTime.Now)?T("安静时段至 ","Quiet hours until ")+s.stop:s.quota>0 && s.used>=s.quota*60?T("今天的应用额度已用完","Daily app budget spent"):T("正在专注   ","Focusing   ")+s.goal,21,"#FFCD9A");
        var row=Row(p);
        Btn(row,T("回到任务","Back to work"),()=>{Render("home");w.Hide();},true);
        Btn(row,T("向助手申请","Ask agent"),()=>Render("agent"));
        if(!s.grace && s.mode=="focus" && s.end>Files.Now && !s.Night(DateTime.Now) && !(s.quota>0 && s.used>=s.quota*60))
          Btn(row,T("收尾 60 秒","Wrap up · 60 s"),()=>{
              s.grace=true;s.allow=denied;s.pass=Files.Now+60000;Save();Render("home");w.Hide();
          });
    }
    void Menu(){
        if(preview)return;
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add(T("打开余晖","Open Afterglow"),null,delegate{Show();});
        menu.Items.Add(T("开始或暂停","Start / pause"),null,delegate{Toggle();});
        menu.Items.Add(T("防护","Rules"),null,delegate{Show();Render("rules");});
        menu.Items.Add(T("退出并停止防护","Quit and stop protection"),null,delegate{Close();});
        var old=tray.ContextMenuStrip;tray.ContextMenuStrip=menu;if(old!=null)old.Dispose();
    }
    void Close(){
        exit=true;timer.Stop();Save();File.Delete(Files.At("policy.json"));
        if(waves!=null){waves.Stop();waves.Dispose();}
        tray.Visible=false;tray.Dispose();w.Close();Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Normal);
    }
    void Refresh(){
        long now=Files.Now;
        int remaining=s.Remaining(now);
        string stamp=String.Format("{0:00}:{1:00}",remaining/60,remaining%60);
        if(clock!=null){
            clock.Text=stamp;
            action.Content=s.end>0?T("暂停","Pause"):s.paused>0?T("继续","Resume"):s.mode=="focus"?T("开始专注","Start focus"):T("开始休息","Start break");
            stats.Text=T("今天  ","Today  ")+s.log.Where(e=>DateTimeOffset.FromUnixTimeMilliseconds(e.at).LocalDateTime.Date==DateTime.Today).Sum(e=>e.minutes)
                +" min     ·     "+s.apps.Length+T(" 个应用"," apps")+"     ·     "+s.sites.Length+T(" 个网站"," sites")+
                (s.quota>0?T("     ·     应用已用 ","     ·     Apps ")+s.used/60+"/"+s.quota+" min":"");
        }
        bool connected=!preview && Files.Recent("browser.ok");
        link.Content=connected?T("网站已连接","Browser linked"):T("连接浏览器","Connect browser");
        string current=s.Night(DateTime.Now)?T("安静时段","Quiet hours"):s.Until(now)>0?T("专注中","Focusing"):s.quota>0&&s.used>=s.quota*60?T("今日额度已用完","Budget spent"):T("准备就绪","Ready");
        if(s.pass>now)current+="   ·   "+s.allow+T(" 放行至 "," allowed until ")+DateTimeOffset.FromUnixTimeMilliseconds(s.pass).LocalDateTime.ToString("HH:mm");
        status.Text=now<noticeUntil?notice:current+(connected?T("   ·   扩展已确认规则","   ·   Rules acknowledged"):T("   ·   网站防护未连接","   ·   Browser offline"));
        if(!preview){
            var hint="Afterglow  "+stamp+"  "+current;
            tray.Text=hint.Substring(0,Math.Min(63,hint.Length));
        }
    }
    void Watch(long now){
        IntPtr h=Foreground();
        string name="";
        if(h!=IntPtr.Zero && s.apps.Length>0){
            uint pid;GetWindowThreadProcessId(h,out pid);
            try{using(var proc=Process.GetProcessById((int)pid))name=proc.ProcessName.ToLowerInvariant();}catch(ArgumentException){}catch(System.ComponentModel.Win32Exception){}
        }
        if(s.Block(name,now)){
            if(lastWindow!=h || warning!=name){
                warningAt=now;warning=name;lastWindow=h;
                Notify(name+T(" 将在 5 秒后最小化"," will minimize in 5 seconds"));
            }else if(now-warningAt>=5000 && Foreground()==h){
                warning="";denied=name;noticeUntil=0;
                ShowWindowAsync(h,6);Render("shield");Show();
            }
        }else{
            warning="";
            if(s.apps.Contains(name) && s.quota>0 && now-lastTick<2500 && s.pass<=now)s.used++;
        }
    }
    void Inbox(long now){
        if(!File.Exists(Files.At("assistant.xml")))return;
        foreach(string path in Directory.GetFiles(Files.Root,"answer-*.json").Take(5)){
            bool good=false;
            try{
                good=s.Receive(Files.Read<Envelope>(Path.GetFileName(path)),File.ReadAllText(Files.At("assistant.xml")),now);
            }catch(IOException){continue;}catch(Exception){good=false;}
            if(good){
                Save();
                foreach(var entry in s.requests)
                    if(answers.ContainsKey(entry.id) && entry.answer!="")answers[entry.id].Text=entry.answer;
                Notify(T("已收到助手的签名回复，打开助手页查看。","Signed reply received. Open Agent to review."));
            }
            else Notify(T("回复已过期或签名无效，未放行。","Expired or invalid reply. Access unchanged."));
            File.Delete(path);
        }
    }
    void Tick(){
        if(quit.WaitOne(0)){Close();return;}
        if(wake.WaitOne(0))Show();
        long now=Files.Now;
        string date=DateTime.Today.ToString("yyyyMMdd");
        if(date!=s.day){s.day=date;s.used=0;Save();}
        if(s.Finish(now)){
            Save();if(page=="home")Render("home");
            Notify(s.mode=="focus"?T("休息结束，可以开始下一轮。","Break complete. Ready for another round."):T("专注完成，准备休息。","Focus complete. Time for a break."));
            System.Media.SystemSounds.Asterisk.Play();
        }
        Watch(now);lastTick=now;Inbox(now);
        if(lastSave==0 || s.quota>0 && now-lastSave>15000)Save();
        Publish();Refresh();
    }
    void Run(string[] args){
        preview=args.Contains("--preview");
        bool recovered=false;
        s=new Session();
        if(!preview){
            Directory.CreateDirectory(Files.Root);
            if(File.Exists(Files.At("state.json"))){
                try{s=Files.Read<Session>("state.json");if(s==null)throw new InvalidDataException();}
                catch{ s=Files.Read<Session>("state.json.bak");File.Move(Files.At("state.json"),Files.At("broken-"+Files.Now+".json"));recovered=true; }
            }
        }else s.english=args.Contains("en");
        using(var stream=File.OpenRead(Asset("Window.xaml")))w=(Window)XamlReader.Load(stream);
        nav=(StackPanel)w.FindName("nav");body=(StackPanel)w.FindName("body");
        status=(TextBlock)w.FindName("status");link=(Button)w.FindName("link");link.Click+=delegate{Render("help");};
        if(!preview){
            tray=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Asset("Afterglow.exe")),Visible=true};
            tray.MouseClick+=(o,e)=>{if(e.Button==Forms.MouseButtons.Left)Show();};
            tray.BalloonTipClicked+=delegate{Show();};
            w.Closing+=(o,e)=>{if(!exit){e.Cancel=true;w.Hide();}};
            w.StateChanged+=delegate{if(w.WindowState==WindowState.Minimized)w.Hide();};
        }
        Menu();Render("home");
        if(preview){
            w.Width=960;w.Height=700;
            var surface=(Grid)w.Content;
            surface.Measure(new Size(960,662));surface.Arrange(new Rect(0,0,960,662));surface.UpdateLayout();
            var bitmap=new RenderTargetBitmap(960,662,96,96,PixelFormats.Pbgra32);bitmap.Render(surface);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using(var stream=File.Create(args[2]))encoder.Save(stream);
            return;
        }
        timer.Interval=TimeSpan.FromSeconds(1);
        timer.Tick+=delegate{try{Tick();}catch(Exception ex){Notify(T("请检查数据目录  ","Check data folder  ")+ex.GetType().Name);}};
        if(!args.Contains("--tray"))Show();
        if(recovered)Notify(T("已从上一次备份恢复。","Recovered the last backup."));
        Tick();timer.Start();
        Dispatcher.Run();
    }
    [STAThread] static int Main(string[] args){
        try{
            if(args.Contains("--preview")){new Desktop().Run(args);return 0;}
            bool first;
            using(var instance=new Mutex(true,"Local\\AfterglowApp-"+Suffix,out first)){
                wake=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\AfterglowShow-"+Suffix);
                quit=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\AfterglowQuit-"+Suffix);
                if(args.Contains("--quit")){if(!first)quit.Set();return 0;}
                if(!first){wake.Set();return 0;}
                new Desktop().Run(args);
            }
            return 0;
        }catch(Exception ex){
            if(args.Contains("--preview"))File.WriteAllText(args[2]+".error",ex.ToString());
            else MessageBox.Show(ex.Message,"Afterglow");
            return 1;
        }
    }
}
