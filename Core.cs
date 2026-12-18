using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Net;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Globalization;
using System.Threading.Tasks;

namespace WaveQueue {
public class Track {
    public string Id, ProgramId, Title, Kind, Local, Audio, Stems, Quality, Error;
    public string State = "等待";
    public bool Split;
    public double Seconds;
    public string Key {get { return Local == null ? "id:"+Id : "file:"+Local; }}
    public string Time {get {return Seconds <= 0 ? "—" : ((int)Seconds/60)+":"+((int)Seconds%60).ToString("00");}}
}
public class QueueData {
    public List<Track> Jobs = new List<Track>();
    public int Cpu = 2;
    public bool Auto;
    public long Version;
    public bool Add(Track t) {
        if(Jobs.Any(x=>String.Equals(x.Key,t.Key,StringComparison.OrdinalIgnoreCase)))return false;
        Jobs.Add(t);return true;
    }
    public Track Next(){return Jobs.FirstOrDefault(t=>t.State=="等待");}
    public void Move(Track t,int delta){int i=Jobs.IndexOf(t),j=i+delta;if(i<0||j<0||j>=Jobs.Count)return;Jobs.RemoveAt(i);Jobs.Insert(j,t);}
    public static QueueData Read(string root){
        QueueData best=null; bool found=false;
        foreach(string n in new[]{"队列A.json","队列B.json"}){
            var path=Path.Combine(root,n);if(!File.Exists(path))continue;found=true;
            try {var d=Json.Parse<QueueData>(File.ReadAllText(path)); if(d.Jobs!=null && d.Cpu>=1 && d.Cpu<=4 && (best==null||d.Version>best.Version))best=d;}catch(Exception){}
        }
        if(best==null && found)throw new IOException("队列文件无法读取。请先备份队列 A、B 两份 JSON 文件，再移出本目录。");
        if(best==null)return new QueueData();
        foreach(var t in best.Jobs) if(t.State!="完成" && t.State!="失败")t.State="等待";
        return best;
    }
    public void Save(string root){
        // exFAT 不支持所有原子替换操作，轮流写入两份快照以保留上一次完整队列。
        long v=Version+1;var path=Path.Combine(root,v%2==1?"队列A.json":"队列B.json");
        Version=v;
        try{var data=Encoding.UTF8.GetBytes(Json.Encode(this));using(var s=new FileStream(path,FileMode.Create,FileAccess.Write,FileShare.None)){s.Write(data,0,data.Length);s.Flush(true);}}
        catch{Version--;throw;}
    }
}
static class Json {
    static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=16000000};}
    public static T Parse<T>(string s){return Serializer().Deserialize<T>(s);}
    public static string Encode(object o){return Serializer().Serialize(o);}
}
public class Song {public string name{get;set;} public long id{get;set;} public long duration{get;set;} public Song[] artists{get;set;} }
public class Episode {public string name{get;set;} public long id{get;set;} public long duration{get;set;} public Song mainSong{get;set;} public Song[] songs{get;set;} }
public class Detail {public int code{get;set;} public Episode program{get;set;} public Song[] songs{get;set;} }
public static class Catalog {
    static bool Allowed(string host){return host=="music.163.com"||host.EndsWith(".music.163.com",StringComparison.OrdinalIgnoreCase)||host=="163cn.tv"||host=="st.music.163.com";}
    static HttpWebRequest Request(Uri u){
        if(u.Scheme!="https"|| !u.IsDefaultPort || !Allowed(u.Host) || u.UserInfo!="") throw new Exception("只支持网易云音乐链接");
        var req=(HttpWebRequest)WebRequest.Create(u);req.AllowAutoRedirect=false;req.Timeout=13000;req.ReadWriteTimeout=13000;
        req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;req.UserAgent="Mozilla/5.0 (Windows NT 10.0; Win64; x64)";req.Referer="https://music.163.com/";return req;
    }
    public static string[] Links(string s){return Regex.Matches(s,@"https?://[^\s，。；、（）《》【】<>“”]+|(?m:^\s*[0-9]{1,15}\s*$)",RegexOptions.IgnoreCase).Cast<Match>().Select(m=>m.Value.Trim().TrimEnd(')',']',',','.',';','\"','\'')).Distinct().ToArray();}
    public static string Address(string input){
        if(Regex.IsMatch(input,@"^[0-9]{1,15}$"))return "program:"+input;
        Uri u=new Uri(Regex.Replace(input,"^http:","https:",RegexOptions.IgnoreCase));
        for(int i=0;i<5;i++){
            var req=Request(u); string path=u.AbsolutePath+u.Query+u.Fragment;
            if(u.Host!="163cn.tv"){
                var m=Regex.Match(path,@"/(program|song)(?:/([0-9]{1,15})(?![0-9])|/?\?(?:[^#\s]*?&)?id=([0-9]{1,15})(?![0-9]))",RegexOptions.IgnoreCase);
                if(m.Success)return m.Groups[1].Value.ToLowerInvariant()+":"+m.Groups[2].Value+m.Groups[3].Value;
            }
            if(u.Host!="163cn.tv" && u.Host!="st.music.163.com" && !u.AbsolutePath.Contains("/short"))break;
            using(var response=(HttpWebResponse)req.GetResponse()){
                string next=response.Headers["Location"];if(String.IsNullOrEmpty(next))break;
                u=new Uri(u,next);if(u.Scheme=="http")u=new UriBuilder(u){Scheme="https",Port=-1}.Uri;
            }
        }
        throw new Exception("请复制单期节目或歌曲的完整分享链接");
    }
    static Track Build(Song s,string kind,string pid,string name){
        string artists=String.Join("、",(s.artists??new Song[0]).Select(a=>a.name).Where(n=>!String.IsNullOrWhiteSpace(n)));
        if(String.IsNullOrWhiteSpace(name))name=s.name??s.id.ToString();
        return new Track{Id=s.id.ToString(),Kind=kind,ProgramId=pid,Title=name+(artists=="" || kind=="主音频"?"":" - "+artists),Seconds=s.duration/1000.0};
    }
    public static List<Track> Select(Detail result,string id,bool program){
        var list=new List<Track>();if(result.code!=200)throw new Exception("网易云未返回可用信息 · "+result.code);
        if(!program){var song=(result.songs??new Song[0]).FirstOrDefault(x=>x.id.ToString()==id);if(song==null)throw new Exception("歌曲不可用");list.Add(Build(song,"歌曲",null,null));return list;}
        var p=result.program;if(p==null||p.id.ToString()!=id)throw new Exception("节目不存在或暂不可用");
        foreach(var s in p.songs??new Song[0]) if(s!=null && s.id>0 && !list.Any(x=>x.Id==s.id.ToString()))list.Add(Build(s,"关联歌曲",id,null));
        if(p.mainSong!=null && p.mainSong.id>0 && !list.Any(x=>x.Id==p.mainSong.id.ToString())){
            var main=Build(p.mainSong,"主音频",id,p.name); if(main.Seconds==0)main.Seconds=p.duration/1000.0;list.Add(main);
        }
        if(list.Count==0)throw new Exception("此节目没有可识别的音频");return list;
    }
    public static bool Preferred(Track t,List<Track> batch){return t.Kind!="主音频"|| !batch.Any(x=>x.ProgramId==t.ProgramId && x.Kind=="关联歌曲");}
    public static List<Track> Resolve(string link){
        string[] address=Address(link).Split(':');string id=address[1];bool program=address[0]=="program";
        string url="https://music.163.com/api/"+(program?"dj/program/detail?id="+id:"song/detail/?id="+id+"&ids=%5B"+id+"%5D");
        using(var resp=Request(new Uri(url)).GetResponse())using(var r=new StreamReader(resp.GetResponseStream(),Encoding.UTF8))return Select(Json.Parse<Detail>(r.ReadToEnd()),id,program);
    }
}
}
