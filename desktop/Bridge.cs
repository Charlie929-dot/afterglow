using System;
using System.IO;
using System.Text;

class Bridge {
    static void Main() {
        // Native messaging uses a little-endian length followed by UTF-8 JSON.
        Directory.CreateDirectory(Files.Root);
        using(var input=new BinaryReader(Console.OpenStandardInput()))
        using(var output=new BinaryWriter(Console.OpenStandardOutput())){
            try {
                string last=null;
                while(true){
                    int count=input.ReadInt32();
                    if(count<1 || count>1024)break;
                    var bytes=input.ReadBytes(count);
                    if(bytes.Length!=count)break;
                    bool online=Files.Recent("policy.json");
                    string value=online ? File.ReadAllText(Files.At("policy.json")) : "{\"online\":false}";
                    if(online && last==value && Encoding.UTF8.GetString(bytes)=="\"applied\"")File.WriteAllText(Files.At("browser.ok"),"");
                    last=value;
                    var reply=Encoding.UTF8.GetBytes(value);
                    output.Write(reply.Length); output.Write(reply); output.Flush();
                }
            } catch(IOException) {}
        }
    }
}
