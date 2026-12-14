// Caldas launcher, GPL-3.0-or-later
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace Caldas;
internal sealed class Profile {
    public readonly string Root, Data, Mods, Snapshots, Logs, Cache, Original, Engine, Shaders;
    public string Title => Path.Combine(Data,"7952987A");
    public string Ini => Path.Combine(Title,"settings.ini");
    public string Prefs => Path.Combine(Root,"launcher.json");
    public string Game => Get("game");
    public string Lib => Get("lib");
    public bool PT => Get("lang")=="pt";
    public string T(string en,string pt) => PT?pt:en;
    public string Get(string key,string fallback="") => values.GetValueOrDefault(key,fallback);
    public bool On(string key) => Get(key)=="1";
    Dictionary<string,string> values = new();
    public void Set(string key,string value) {
        var next = new Dictionary<string,string>(values) {[key]=value};
        Write(Prefs, JsonSerializer.Serialize(next,new JsonSerializerOptions{WriteIndented=true}));
        values=next;
    }
    static void Write(string file,string text) {
        var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(tmp,text,new UTF8Encoding(false));
        File.Move(tmp,file,true);
    }
    static void Plain(string p) {
        if ((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Link / ligação: "+p);
    }
    public static void CopyTree(string from,string dest) {
        Plain(from);
        Directory.CreateDirectory(dest);
        Plain(dest);
        foreach (var f in Directory.EnumerateFiles(from)) {
            Plain(f);
            File.Copy(f,Path.Combine(dest,Path.GetFileName(f)));
        }
        foreach(var d in Directory.EnumerateDirectories(from)) CopyTree(d,Path.Combine(dest,Path.GetFileName(d)));
    }
    public Profile(string? test=null) {
        var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var original=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"app.skuza.vodka");
        string config=Path.Combine(original,"launcher-config.json");
        Root=test??Path.Combine(local,"CaldasLauncher");
        Data=Path.Combine(Root,"data");
        Mods=Path.Combine(Root,"mods");
        Logs=Path.Combine(Root,"logs");
        Snapshots=Path.Combine(Root,"backups");
        Cache=test==null?Path.Combine(local,"CaldasTextureLab1","cache"):Path.Combine(Root,"cache");
        Engine=Path.Combine(AppContext.BaseDirectory,"runtime","vodka.exe");
        Shaders=Path.Combine(AppContext.BaseDirectory,"runtime","shader-replace");
        foreach(var d in new[]{Root,Data,Mods,Logs,Snapshots,Cache}){Directory.CreateDirectory(d);Plain(d);}
        JsonElement configRoot=default;
        if(File.Exists(config))try {configRoot=JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(config));}catch(JsonException){}
        string Read(string section,string name,string def) {
            if(configRoot.ValueKind==JsonValueKind.Object && configRoot.TryGetProperty(section,out var sect)
                && sect.ValueKind==JsonValueKind.Object && sect.TryGetProperty(name,out var val)
                && !string.IsNullOrWhiteSpace(val.ToString())) return val.ToString();
            return def;
        }
        Original=Path.Combine(Read("paths","dataDir",Path.Combine(original,"data")),"7952987A");
        if(File.Exists(Prefs)) values=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Prefs))??new();
        else {
            values["game"]=Read("paths","gameDir","");
            values["lib"]=Path.GetDirectoryName(Read("paths","larpExe",Path.Combine(local,"VODKA","vodka.exe")))??"";
            foreach(var pair in new[]{("console","series-s"),("resolution","1920x1080"),("dlssPreset","default"),("subrenderWorkers","8")})
                values[pair.Item1]=Read("launch",pair.Item1,pair.Item2);
            foreach(var key in new[]{"skipIntro","autoMinimize","perfOverlay","vsync","asyncCompute","lazyPipelines","allowTearing"})
                values[key]=Read("launch",key,key is "autoMinimize" or "skipIntro"?"true":"false").ToLowerInvariant()=="true"?"1":"0";
            values["gaps"]=values["tls"]=values["autoBackup"]="1";
            values["lang"]="en";
            Set("mods","0");
        }
        if(!Directory.Exists(Title)) {
            string temp=Path.Combine(Data,"initial-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            if(Directory.Exists(Original)) {
                Plain(Original);
                foreach(var key in new[]{"saves","storage"}) {
                    string p=Path.Combine(Original,key);
                    if(Directory.Exists(p)) CopyTree(p,Path.Combine(temp,key));
                }
                var cfg=Path.Combine(Original,"settings.ini");
                if(File.Exists(cfg)){Plain(cfg);File.Copy(cfg,Path.Combine(temp,"settings.ini"));}
            }
            Directory.Move(temp,Title);
        }
        Plain(Title);
        if(!File.Exists(Ini)) Write(Ini,"[picture]\n");
        Plain(Ini);
    }
    public string Pic(string key) {
        var match=Regex.Match(File.ReadAllText(Ini),@"(?im)^[ \t]*"+Regex.Escape(key)+@"[ \t]*=[ \t]*([^;\r\n#]*)");
        return match.Success?match.Groups[1].Value.Trim().ToLowerInvariant():"default";
    }
    public void Picture(string key,string value) {
        var lines=File.ReadAllLines(Ini).ToList();
        var pattern=new Regex(@"^\s*"+Regex.Escape(key)+@"\s*=",RegexOptions.IgnoreCase);
        int i=lines.FindIndex(x=>pattern.IsMatch(x));
        if(value=="default")lines.RemoveAll(x=>pattern.IsMatch(x));
        else if(i>=0) lines[i]=key+" = "+value;
        else {
            i=lines.FindIndex(x=>x.Trim().Equals("[picture]",StringComparison.OrdinalIgnoreCase));
            if(i<0){lines.Add("[picture]");i=lines.Count-1;}
            lines.Insert(i+1,key+" = "+value);
        }
        Write(Ini,string.Join("\n",lines)+"\n");
    }
    public string[] Backups()=>Directory.GetDirectories(Snapshots,"20*").OrderByDescending(x=>x).ToArray();
    public string Backup(string kind) {
        string stamp=DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")+"_"+kind;
        var dest=Path.Combine(Snapshots,stamp);
        var temp=Path.Combine(Snapshots,"new-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        foreach(var name in new[]{"saves","storage"}) {
            var from=Path.Combine(Title,name);
            if(Directory.Exists(from)) CopyTree(from,Path.Combine(temp,name));
        }
        File.Copy(Ini,Path.Combine(temp,"settings.ini"));
        Directory.Move(temp,dest);
        return dest;
    }
    public void Restore(string src) {
        if(!Directory.Exists(Path.Combine(src,"saves")) && !Directory.Exists(Path.Combine(src,"storage")))
            throw new IOException(T("This snapshot has no save data.","Esta cópia não contém progresso."));
        Plain(src);Plain(Title);
        var staged=Path.Combine(Data,"staged-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staged);
        foreach(var name in new[]{"saves","storage"}) {
            var from=Path.Combine(src,name);
            if(Directory.Exists(from)) CopyTree(from,Path.Combine(staged,name));
        }
        File.Copy(Ini,Path.Combine(staged,"settings.ini"));
        var old=Path.Combine(Snapshots,DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")+"_previous");
        Directory.Move(Title,old);
        try{Directory.Move(staged,Title);}catch{Directory.Move(old,Title);throw;}
    }
    public static bool Plugin(string f)=>Path.GetExtension(f).ToLowerInvariant() is ".asi" or ".dll";
    public static bool Disabled(string f)=>f.EndsWith(".off",StringComparison.OrdinalIgnoreCase);
    public string[] Plugins()=>Directory.GetFiles(Mods).Where(f=>Plugin(Disabled(f)?f[..^4]:f)).OrderBy(x=>x).ToArray();
    public void Install(string source) {
        Plain(source);
        var dst=Path.Combine(Mods,Path.GetFileName(source));
        if(!Plugin(source)||File.Exists(dst)||File.Exists(dst+".off"))throw new IOException(T("Choose a new DLL or ASI file.","Seleciona um ficheiro DLL ou ASI novo."));
        File.Copy(source,dst+".off");
    }
    public void ToggleMod(string file) {
        Plain(file);File.Move(file,Disabled(file)?file[..^4]:file+".off");
    }
    public string[] Problems() {
        var items=new List<string>();
        void Need(string path,string label){if(!File.Exists(path))items.Add(label);}
        Need(Engine,"runtime\\vodka.exe");
        if(!Directory.Exists(Shaders)||!Directory.EnumerateFiles(Shaders,"*.dxil").Any())items.Add("shader-replace");
        Need(Path.Combine(Game,"game_scarlett_master.exe"),T("Game folder","Pasta do jogo"));
        Need(Path.Combine(Lib,"D3D12","D3D12Core.dll"),"D3D12");
        Need(Path.Combine(Lib,"SDL3.dll"),"SDL3");
        var up=Pic("upscaler");var fg=Pic("frame_generation");var gen=Pic("frame_generator");
        if(up=="dlss")Need(Path.Combine(Lib,"dlss","nvngx_dlss.dll"),"DLSS");
        if(up=="xess")Need(Path.Combine(Lib,"xess","libxess.dll"),"XeSS");
        if(up=="fsr"||gen=="fsr")Need(Path.Combine(Lib,"fsr","amd_fidelityfx_loader_dx12.dll"),"FSR");
        if(fg is "2x" or "3x" or "4x") {
            if(up=="off")items.Add(T("Turn off frame generation or choose an upscaler.","Desliga a geração de fotogramas ou escolhe um método de ampliação."));
            if(gen=="dlss")Need(Path.Combine(Lib,"streamline","sl.interposer.dll"),"Streamline");
            if(gen=="xess")Need(Path.Combine(Lib,"xess","libxess_fg.dll"),"XeSS FG");
            if(gen is "fsr" or "xess" && fg!="2x")items.Add(T("Use 2× with this frame generator.","Usa 2× com este gerador de fotogramas."));
        }
        return items.ToArray();
    }
    static byte[] Hash(string path) {using var stream=File.OpenRead(path);return SHA256.HashData(stream);}
    static void Stage(string from,string to) {
        if(File.Exists(to)&&Hash(from).SequenceEqual(Hash(to)))return;
        var part=to+"."+Guid.NewGuid().ToString("N");
        File.Copy(from,part);
        if(!Hash(from).SequenceEqual(Hash(part)))throw new IOException(Path.GetFileName(from));
        File.Move(part,to,true);
    }
    public ProcessStartInfo Command(bool verify) {
        var missing=Problems();
        if(missing.Length>0)throw new IOException(string.Join("\n",missing));
        var bin=Path.Combine(Root,"bin");
        Directory.CreateDirectory(Path.Combine(bin,"D3D12"));Plain(bin);Plain(Path.Combine(bin,"D3D12"));
        var exe=Path.Combine(bin,"vodka.exe");
        Stage(Engine,exe);
        foreach(var f in new[]{@"D3D12\D3D12Core.dll","SDL3.dll"})Stage(Path.Combine(Lib,f),Path.Combine(bin,f));
        if(Directory.Exists(Path.Combine(bin,"mods")) && Directory.EnumerateFiles(Path.Combine(bin,"mods")).Any(Plugin))
            throw new IOException(T("Move unmanaged plugins out of ","Remove os plugins não geridos da pasta ")+Path.Combine(bin,"mods"));
        var p=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=bin,
            RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        var env=p.Environment;
        foreach(var k in env.Keys.Where(k=>k.StartsWith("LARP_",StringComparison.OrdinalIgnoreCase)).ToArray())env.Remove(k);
        void E(string k,string v)=>env["LARP_"+k]=v;
        E("GAME_DIR",Game);E("DATA_DIR",Data);E("CACHE_DIR",Cache);E("SHADER_REPLACE",Shaders);E("LOG","info");env["NO_COLOR"]="1";
        foreach(var dir in new[]{"dlss","fsr","xess","streamline"})E(dir.ToUpperInvariant()+(dir=="streamline"?"_DIR":"_PATH"),Path.Combine(Lib,dir));
        E("TEX_LOCAL_INFO",Get("tls"));E("TEX_REUSE_GAPS",Get("gaps"));
        E("RESOLUTION",Get("resolution"));E("RT","hardware");E("SUBRENDER_WORKERS",Get("subrenderWorkers"));
        E("PERF_OVERLAY",Get("perfOverlay"));E("LAZY_PIPELINES",Get("lazyPipelines"));
        if(!On("asyncCompute"))E("ASYNC_COMPUTE","0");
        if(!On("allowTearing"))E("NO_TEARING","1");
        if(On("vsync"))E("VSYNC","1");
        if(Get("dlssPreset")!="default")E("DLSS_PRESET",Get("dlssPreset"));
        if(verify||!On("mods"))E("NO_MODS","1");else E("MODS_DIR",Mods);
        var bindings=Path.Combine(Root,"bindings.ini");
        if(!File.Exists(bindings)&&File.Exists(Path.Combine(Game,"bindings.ini")))File.Copy(Path.Combine(Game,"bindings.ini"),bindings);
        if(File.Exists(bindings))E("MNK_BINDINGS",bindings);
        foreach(var x in new[]{"run",Path.Combine(Game,"game_scarlett_master.exe"),"--console",Get("console")})p.ArgumentList.Add(x);
        if(!verify) {
            p.ArgumentList.Add("--execute");
            if(On("skipIntro")){p.ArgumentList.Add("--");p.ArgumentList.Add("-skipToIIS");}
        }
        return p;
    }
    public async Task Run(bool verify) {
        var info=Command(verify);
        if(!verify && On("autoBackup"))Backup("auto");
        var log=Path.Combine(Logs,DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+(verify?"-check":"-play")+".log");
        using var output=new StreamWriter(log,false,Encoding.UTF8){AutoFlush=true};
        using var process=new Process{StartInfo=info};
        bool verified=false,missing=false;
        void Record(object sender,DataReceivedEventArgs e) {
            if(e.Data==null)return;
            lock(output) {
                output.WriteLine(e.Data);
                if(verify) {
                    if(e.Data.Contains("not executing"))verified=true;
                    if(Regex.IsMatch(e.Data,@"\b[1-9]\d* missing"))missing=true;
                }
            }
        }
        process.OutputDataReceived+=Record;process.ErrorDataReceived+=Record;
        process.Start();process.BeginOutputReadLine();process.BeginErrorReadLine();
        await process.WaitForExitAsync().ConfigureAwait(false);
        if(process.ExitCode!=0||verify&&(!verified||missing))
            throw new IOException(T("Check the session log","Consulta o registo da sessão")+" ("+process.ExitCode+")\n"+log);
    }
}
