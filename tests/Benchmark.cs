using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using RecNetPlugin;
using RecNetPlugin.Patches;
using BestHTTP;
internal static class Benchmark
{
    internal static void RunManaged()
    {
        var body=File.ReadAllText(Directory.GetFiles(Path.Combine(AppContext.BaseDirectory,"maps"),"recflare-https-proxy-443-0.json").Single());
        Plugin.Debug.Value=false;
        Plugin.Settings=new(new Uri("https://ns.rec.example.com"),"192.168.1.219",5058,"eu","7a6eafd9-8a49-47bd-98da-c743525a3e72");
        var prefix=typeof(SendRequestPatch).GetMethod("Prefix", BindingFlags.NonPublic|BindingFlags.Static).CreateDelegate<Action<HTTPRequest>>();
        var reply=new HTTPResponse{StatusCode=200,DataAsText=body};
        void Run(){
         var r=new HTTPRequest{Uri=new("https://ns.rec.net/"),Callback=(_,resp)=>{if(resp!=reply)throw new Exception();}};
         prefix(r); r.Callback(r,reply);
        }
        for(int i=0;i<1000;i++)Run();
        var proc=Process.GetCurrentProcess();
        for(int pass=0;pass<5;pass++){
         GC.Collect();var cpu=proc.TotalProcessorTime;
         long bytes=GC.GetAllocatedBytesForCurrentThread();
         for(int i=0;i<5000;i++)Run();
         long alloc=GC.GetAllocatedBytesForCurrentThread()-bytes;
         Console.WriteLine($"{(proc.TotalProcessorTime-cpu).TotalMilliseconds/5} us {alloc/5000} bytes");
        }
    }
}
