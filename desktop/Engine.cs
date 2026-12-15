using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

public static class Files {
#if ISOLATED_TEST
    public static readonly string Root = Environment.GetEnvironmentVariable("AFTERGLOW_INBOX");
#else
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Afterglow", "Data");
#endif
    public static string At(string name) { return Path.Combine(Root, name); }
    public static long Now { get { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } }
    public static string Json(object data) { return new JavaScriptSerializer { MaxJsonLength=8000000 }.Serialize(data); }
    public static T Read<T>(string name) {
        return new JavaScriptSerializer { MaxJsonLength=8000000 }.Deserialize<T>(File.ReadAllText(At(name)));
    }
    public static void Save(string name, object data) {
        string path = At(name), temp = path + "." + Guid.NewGuid().ToString("N");
        File.WriteAllText(temp, Json(data), new UTF8Encoding(false));
        try {
            if (File.Exists(path)) File.Replace(temp, path, name=="state.json" ? path+".bak" : null);
            else File.Move(temp,path);
        } finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    public static bool Recent(string name) {
        return File.Exists(At(name)) && DateTime.UtcNow.Subtract(File.GetLastWriteTimeUtc(At(name))).TotalSeconds < 12;
    }
}
public class Entry {
    public string text="", target="", answer="", id=Guid.NewGuid().ToString("N");
    public long at=Files.Now;
    public int minutes;
}
public class Envelope { public string payload, signature; }
public class Decision { public string id, reply; public int minutes; public long timestamp; }
public class Session {
    public string goal="", mode="focus", start="22:00", stop="07:00", day="", allow="";
    public bool english, nightly, grace, guided;
    public int focus=25, rest=5, longer=15, paused, quota, used;
    public long end, pass;
    public string[] apps=new string[0], sites={"youtube.com","bilibili.com","x.com","instagram.com","reddit.com","douyin.com"};
    public List<Entry> log=new List<Entry>(), later=new List<Entry>(), requests=new List<Entry>();
    public int Duration { get { return mode=="focus"?focus:mode=="short"?rest:longer; } }
    public int Remaining(long now) { return end>0 ? (int)Math.Max(0,(end-now+999)/1000) : paused>0 ? paused : Duration*60; }
    public void Toggle(long now) {
        if(end>0){paused=Remaining(now); end=0;}
        else { end=now+Remaining(now)*1000L; paused=0; }
    }
    public void Change(string next) { end=paused=0; mode=next; grace=false; }
    public bool Finish(long now) {
        if(end==0 || end>now)return false;
        if(mode=="focus"){
            log.Insert(0,new Entry { at=end, text=goal, minutes=focus });
            if(log.Count>2000)log.RemoveAt(log.Count-1);
            Change("short");
        } else Change("focus");
        return true;
    }
    public static bool TimeValid(string s) { return Regex.IsMatch(s,@"^([01]\d|2[0-3]):[0-5]\d$"); }
    public bool Night(DateTime t) {
        if(!nightly)return false;
        var a=TimeSpan.Parse(start); var b=TimeSpan.Parse(stop);
        return a<b ? t.TimeOfDay>=a && t.TimeOfDay<b : t.TimeOfDay>=a || t.TimeOfDay<b;
    }
    public long Until(long now) {
        DateTime t=DateTimeOffset.FromUnixTimeMilliseconds(now).LocalDateTime;
        long result=mode=="focus" && end>now?end:0;
        if(Night(t)){
            DateTime b=t.Date+TimeSpan.Parse(stop);
            if(b<=t)b=b.AddDays(1);
            result=Math.Max(result,new DateTimeOffset(b).ToUnixTimeMilliseconds());
        }
        return result;
    }
    public bool Block(string app,long now){
        return apps.Contains(app) && !(allow==app && pass>now) && (Until(now)>0 || quota>0 && used>=quota*60);
    }
    public static string[] List(string raw,bool domains) {
        string[] list=Regex.Split(raw.ToLowerInvariant().Trim(),@"[\s,，;；]+").Where(x=>x.Length>0)
            .Select(x=>domains ? x : Regex.Replace(x,@"\.exe$","")).Distinct().ToArray();
        if(list.Length>100)throw new FormatException();
        foreach(string s in list){
            if(domains){
                if(s.Length>253 || !Regex.IsMatch(s,@"^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$"))throw new FormatException(s);
            } else if(!Regex.IsMatch(s,@"^[a-z0-9_\-\.]{1,64}$") ||
               " afterglow explorer taskmgr winlogon dwm lockapp logonui csrss system settings systemsettings securityhealthsystray startmenuexperiencehost shellexperiencehost ".Contains(" "+s+" "))throw new FormatException(s);
        }
        return list;
    }
    public bool Receive(Envelope msg,string xml,long now){
        using(var rsa=new RSACryptoServiceProvider()){
            rsa.PersistKeyInCsp=false; rsa.FromXmlString(xml);
            if(rsa.KeySize<2048 || !rsa.VerifyData(Encoding.UTF8.GetBytes(msg.payload),"SHA256",Convert.FromBase64String(msg.signature)))return false;
        }
        var d=new JavaScriptSerializer().Deserialize<Decision>(msg.payload);
        var req=requests.Find(x=>x.id==d.id && x.answer=="");
        if(req==null || String.IsNullOrWhiteSpace(d.reply) || d.reply.Length>600 || d.minutes<0 || d.minutes>60 || d.minutes>req.minutes ||
           d.timestamp>now+30000 || d.timestamp<now-300000 || d.timestamp<req.at-30000)return false;
        req.answer=d.reply;
        if(d.minutes>0){allow=req.target;pass=d.timestamp+d.minutes*60000L;}
        return true;
    }
}
