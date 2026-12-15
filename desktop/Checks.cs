using System;
using System.Security.Cryptography;
using System.Text;
class Checks {
    static void Check(bool ok){if(!ok)throw new Exception("Unexpected rule result");}
    static void Main(){
        var s=new Session{apps=new[]{"example"},nightly=true};
        Check(s.Night(DateTime.Today.AddHours(23)) && s.Night(DateTime.Today.AddHours(6)) && !s.Night(DateTime.Today.AddHours(7)));
        s.nightly=false;
        long t=Files.Now;
        s.Toggle(t);Check(s.Block("example",t) && !s.Block("other",t));
        s.Toggle(t+5000);Check(s.paused==1495 && !s.Block("example",t+6000));
        s.Toggle(t+10000);Check(s.Finish(t+1510000)&& !s.Finish(t+1510000) && s.log.Count==1 && s.mode=="short");
        s.quota=1;s.used=60;Check(s.Block("example",t));
        var item=new Entry{target="example",minutes=10};s.requests.Add(item);
        using(var rsa=new RSACryptoServiceProvider(2048)){
            rsa.PersistKeyInCsp=false;
            string xml=rsa.ToXmlString(false);
            string raw=Files.Json(new {id=item.id,minutes=5,reply="OK",timestamp=t});
            var env=new Envelope{payload=raw+" ",signature=Convert.ToBase64String(rsa.SignData(Encoding.UTF8.GetBytes(raw),"SHA256"))};
            Check(!s.Receive(env,xml,t));
            env.payload=raw;Check(!s.Receive(env,xml,t+310000));
            Check(s.Receive(env,xml,t) && !s.Block("example",t) && !s.Receive(env,xml,t) && s.Block("example",t+301000));
        }
        Check(Session.List("Example.EXE, example",false).Length==1);
        try{Session.List("explorer",false);Check(false);}catch(FormatException){}
        Console.WriteLine("PASS timer, midnight, quota, app filtering, grant expiry, signature, replay");
    }
}
