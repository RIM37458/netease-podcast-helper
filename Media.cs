using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Globalization;
using System.Threading.Tasks;

namespace WaveQueue {
public class Media {
    readonly string root,bin,refs,oldStems;
    public readonly string Audio,Stems;
    string Python {get{return Path.Combine(bin,@"CPU\python.exe");}}
    string Model {get{return Path.Combine(bin,@"CPU\models\hub\checkpoints\955717e8-8726e21a.th");}}
    static readonly string[] Parts={"bass","drums","vocals","other"};
    public Media(string folder,string tools=null){
        root=Path.GetFullPath(folder);bin=tools??Path.Combine(root,"程序");Audio=Path.Combine(root,"原音频");Stems=Path.Combine(root,"四轨");
        var samples=Path.GetFullPath(Path.Combine(root,@"..\02_LMMS工程与采样\lmms\samples"));refs=Path.Combine(samples,"References");oldStems=Path.Combine(samples,"Separated");
    }
    public string PathOf(string s){return String.IsNullOrEmpty(s)?null:Path.GetFullPath(Path.Combine(root,s));}
    string Portable(string path){foreach(var dir in new[]{Audio,Stems,refs,oldStems})if(path.StartsWith(dir+"\\",StringComparison.OrdinalIgnoreCase))return (dir==refs||dir==oldStems?@"..\02_LMMS工程与采样\lmms\samples\":"")+Path.GetFileName(dir)+path.Substring(dir.Length);return path;}
    public static string Safe(string title){
        var clean=Regex.Replace(title,@"[\x00-\x1f<>:""/\\|?*]+"," ").Trim().TrimEnd('.');
        if(clean.Length>70)clean=clean.Substring(0,70).TrimEnd('.',' ');if(clean.Length>0 && Char.IsHighSurrogate(clean[clean.Length-1]))clean=clean.Substring(0,clean.Length-1);
        if(clean.Length==0||Regex.IsMatch(clean,@"^(con|aux|prn|nul|com\d|lpt\d)(\.|$)",RegexOptions.IgnoreCase))clean="音乐_"+clean;return clean;
    }
    static string SHA(string file){using(var alg=SHA256.Create())using(var s=File.OpenRead(file))return BitConverter.ToString(alg.ComputeHash(s)).Replace("-","").ToLowerInvariant();}
    static string Quote(string arg){if(arg.IndexOf('"')>=0)throw new Exception("路径包含非法字符");return "\""+arg+new string('\\',arg.Length-arg.TrimEnd('\\').Length)+"\"";}
    string Run(string exe,Action<string> progress,params string[] args){
        var start=new ProcessStartInfo(Path.Combine(bin,exe),String.Join(" ",args.Select(Quote))){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=bin};
        start.EnvironmentVariables["PATH"]=Path.Combine(bin,"CPU")+";"+Environment.SystemDirectory+";"+Environment.GetFolderPath(Environment.SpecialFolder.Windows);start.EnvironmentVariables["PYTHONUTF8"]="1";start.EnvironmentVariables["PYTHONDONTWRITEBYTECODE"]="1";
        using(var p=new Process{StartInfo=start}){
            var output=new StringBuilder();string last=""; var gate=new object();
            Action<string,bool> read=(s,err)=>{if(String.IsNullOrWhiteSpace(s))return; lock(gate){if(err)last=s;else output.AppendLine(s);if(progress!=null){var m=Regex.Match(s,@"(?<![\d.])(\d{1,3})(?:\.\d+)?%"); if(m.Success)progress(m.Groups[1].Value+"%");}}};
            p.OutputDataReceived+=(sender,e)=>read(e.Data,false);p.ErrorDataReceived+=(sender,e)=>read(e.Data,true);
            p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();
            if(p.ExitCode!=0)throw new Exception(last==""?Path.GetFileName(exe)+" 未正常结束":last);return output.ToString();
        }
    }
    public string Existing(Track t){
        if(t.Local!=null)return PathOf(t.Local);
        if(!Regex.IsMatch(t.Id??"",@"^\d{1,15}$"))throw new Exception("音频编号无效");
        foreach(var dir in new[]{Audio,refs})if(Directory.Exists(dir)){
            var found=Directory.EnumerateFiles(dir,"*",SearchOption.AllDirectories).FirstOrDefault(f=>Path.GetFileNameWithoutExtension(f).EndsWith("["+t.Id+"]")&&Regex.IsMatch(f,@"\.(mp3|wav|flac|ogg|m4a|aac|opus|webm)$",RegexOptions.IgnoreCase));if(found!=null)return found;
        }return null;
    }
    public void Check(Track t,string path){
        var probe=Run("ffprobe.exe",null,"-v","error","-select_streams","a:0","-show_entries","format=duration,bit_rate:stream=codec_name,sample_rate,channels","-of","json",path);
        var data=Json.Parse<Dictionary<string,object>>(probe);var format=(Dictionary<string,object>)data["format"];
        var stream=((System.Collections.IEnumerable)data["streams"]).Cast<Dictionary<string,object>>().FirstOrDefault();if(stream==null)throw new Exception("缺少音轨");
        var seconds=Convert.ToDouble(format["duration"],CultureInfo.InvariantCulture);
        if(seconds<=0 || (t.Seconds>0 && Math.Abs(seconds-t.Seconds)>Math.Max(3,t.Seconds*0.02)))throw new Exception("时长与节目记录不符，可能只有试听片段");
        Run("ffmpeg.exe",null,"-v","error","-nostdin","-xerror","-i",path,"-map","0:a:0","-f","null","-");
        t.Seconds=seconds;t.Quality=Math.Round(Convert.ToDouble(format["bit_rate"],CultureInfo.InvariantCulture)/1000)+" kbps · "+stream["sample_rate"]+" Hz";
    }
    public string Download(Track t,Action<string> report){
        bool main=t.Kind=="主音频";var id=main?t.ProgramId:t.Id;
        if(!Regex.IsMatch(id??"",@"^\d{1,15}$")||!Regex.IsMatch(t.Id??"",@"^\d{1,15}$"))throw new Exception("无效编号");
        string url="https://music.163.com/#/"+(main?"program":"song")+"?id="+id;
        string cache=Path.Combine(root,"下载缓存");Directory.CreateDirectory(cache);
        report("下载中");Run("yt-dlp.exe",s=>report("下载 "+s),"--ignore-config","--no-update","--encoding","utf-8","--no-playlist","--no-overwrites","--newline","--socket-timeout","20","--retries","2","--extractor-retries","1","--ffmpeg-location",bin,"-f","bestaudio/best","-S","abr,asr","-P",cache,"-o","%(id)s.%(ext)s",url);
        var f=Directory.EnumerateFiles(cache,t.Id+".*").FirstOrDefault(x=>Regex.IsMatch(x,@"\.(mp3|wav|flac|ogg|m4a|aac|opus|webm)$",RegexOptions.IgnoreCase));
        if(f==null)throw new Exception("没有找到与节目编号匹配的完整音频");
        report("校验中");try{Check(t,f);}catch{File.Move(f,f+"."+Guid.NewGuid().ToString("N")+".invalid");throw;}
        var dest=Path.Combine(Audio,Safe(t.Title)+" ["+t.Id+"]"+Path.GetExtension(f));File.Move(f,dest);return dest;
    }
    static bool HasParts(string dir){return Parts.All(n=>File.Exists(Path.Combine(dir,n+".wav")) && new FileInfo(Path.Combine(dir,n+".wav")).Length>44);}
    public string FindStems(string hash){
        foreach(var dir in new[]{Stems,oldStems})if(Directory.Exists(dir))foreach(var f in Directory.EnumerateFiles(dir,"separation.json",SearchOption.AllDirectories)){
            try{var obj=Json.Parse<Dictionary<string,object>>(File.ReadAllText(f));if(String.Equals((string)obj["source_sha256"],hash,StringComparison.OrdinalIgnoreCase) && HasParts(Path.GetDirectoryName(f)))return Path.GetDirectoryName(f);}catch(Exception){}
        }return null;
    }
    public void ProcessOne(Track t,int cpu,Action<string> report){
        Directory.CreateDirectory(Audio);Directory.CreateDirectory(Stems);
        string source=Existing(t);bool reused=source!=null;
        if(reused){if(!File.Exists(source))throw new Exception("找不到原文件，请重新选择");report("校验中");Check(t,source);}else source=Download(t,report);
        t.Audio=Portable(source);if(reused)t.Quality="已有 · "+t.Quality;
        if(!t.Split)return;
        report("核对四轨");var hash=SHA(source);var dir=FindStems(hash);
        if(dir==null){
            if(!File.Exists(Python)||!File.Exists(Model))throw new Exception("原音频已保留。请完整解压分享包，检查程序目录下的 CPU 组件。");
            if(SHA(Model)!="8726e21a993978c7ba086d3872e7608d7d5bfca646ca4aca459ffda844faa8b4")throw new Exception("本机分轨模型校验不符");
            if(new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace<t.Seconds*1411200+67108864)throw new Exception("四轨输出空间不足，原音频已保留");
            report("分轨中");Run(Python,s=>report("分轨 "+s),"-I","-B",Path.Combine(bin,"separate.py"),"separate",source,"--output",Stems,"--threads",cpu.ToString());
            dir=FindStems(hash);if(dir==null)throw new Exception("未找到四条完整的分轨文件");
        }
        t.Stems=Portable(dir);
    }
}
}
