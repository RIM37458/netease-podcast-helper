using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Net;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;
namespace WaveQueue {
class StudioButton:Button {
    public bool Primary;
    bool hot,down;
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=down=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=true;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=new GraphicsPath()){
            int d=Primary?Height-2:14;
            path.AddArc(1,1,d,d,180,90);path.AddArc(Width-d-1,1,d,d,270,90);path.AddArc(Width-d-1,Height-d-1,d,d,0,90);path.AddArc(1,Height-d-1,d,d,90,90);path.CloseFigure();
            var color=down?Color.FromArgb(144,16,35):hot?FlatAppearance.MouseOverBackColor:BackColor;
            using(var brush=new SolidBrush(color))g.FillPath(brush,path);
            using(var pen=new Pen(Focused && ShowFocusCues?Color.MistyRose:Primary?color:FlatAppearance.BorderColor))g.DrawPath(pen,path);
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,Enabled?ForeColor:Color.RosyBrown,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        }
    }
    protected override void OnPaintBackground(PaintEventArgs e){if(Parent!=null)e.Graphics.Clear(Parent.BackColor);}
}
public class Desk:Form {
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int key,ref int value,int size);
    static void Tint(Form form){int dark=1,red=0x001C104E,light=0x00F1F2FF;
        if(DwmSetWindowAttribute(form.Handle,20,ref dark,4)!=0)DwmSetWindowAttribute(form.Handle,19,ref dark,4);
        DwmSetWindowAttribute(form.Handle,35,ref red,4);DwmSetWindowAttribute(form.Handle,36,ref light,4);
    }
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Tint(this);}

    readonly string root;
    readonly QueueData queue;
    readonly Media media;
    readonly Color ink=Color.FromArgb(255,241,242),muted=Color.FromArgb(238,185,190),accent=Color.FromArgb(215,25,48),line=Color.FromArgb(114,40,52),paper=Color.FromArgb(37,9,15),panel=Color.FromArgb(54,16,25),rose=Color.FromArgb(255,129,135);
    readonly Panel spectrum=new Panel();
    Label signal;
    void Trace(object sender,PaintEventArgs e){
        var g=e.Graphics;int w=spectrum.Width,h=spectrum.Height;int count=Math.Max(1,queue.Jobs.Count);
        double progress=queue.Jobs.Count(t=>t.State=="完成"||t.State=="失败")/(double)count;
        if(active!=null){var m=System.Text.RegularExpressions.Regex.Match(active.State,@"(\d+)%");if(m.Success)progress+=Double.Parse(m.Groups[1].Value)/(100*count);}
        using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,w,h),accent,rose,0f))using(var dim=new SolidBrush(line)){
            for(int x=0;x<w;x+=5){double a=x/(double)w;double v=Math.Pow(Math.Sin(Math.PI*a),0.7)*(.35+.65*Math.Abs(Math.Cos(9*a+.8)))*(.25+.75*Math.Abs(Math.Sin(127*a)*Math.Cos(49*a)+.3*Math.Sin(39*a)));int height=Math.Min(h-1,2+(int)(v*(h-4)));
                g.FillRectangle(queue.Jobs.Count==0||a<progress?(Brush)brush:dim,x,(h-height)/2,3,height);}
        }
    }
    void Status(){spectrum.Invalidate();signal.Text=active!=null?(paused?"●  等待暂停":"●  "+active.State):paused?"●  已暂停":queue.Next()!=null?"●  等待开始":queue.Jobs.Any(j=>j.State=="失败")?"●  部分失败":queue.Jobs.Count>0?"●  处理完成":"●  准备就绪";signal.ForeColor=paused?ink:rose;}
    readonly DataGridView grid=new DataGridView();
    readonly TextBox input=new TextBox();
    readonly CheckBox auto=new CheckBox();

    Label summary,detail,empty; Button run,parse;
    Track active;bool paused,reading,painting;
    const AnchorStyles Wide=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
    const AnchorStyles End=AnchorStyles.Bottom|AnchorStyles.Right;
    const AnchorStyles Low=AnchorStyles.Bottom|AnchorStyles.Left;
    T Put<T>(T c,int x,int y,int w,int h,AnchorStyles a=AnchorStyles.Left|AnchorStyles.Top) where T:Control {c.SetBounds(x,y,w,h);c.Anchor=a;Controls.Add(c);return c;}
    Label Caption(string text,int x,int y,int w,int h,float size,bool bold=false,AnchorStyles a=AnchorStyles.Top|AnchorStyles.Left){return Put(new Label{Text=text,AutoEllipsis=true,Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular),TextAlign=ContentAlignment.MiddleLeft,ForeColor=bold?ink:muted},x,y,w,h,a);}
    Button Btn(string text,int x,int y,int w,int h,Action action,AnchorStyles a=AnchorStyles.Top|AnchorStyles.Left,bool primary=false){var b=new StudioButton{Primary=primary,Text=text,FlatStyle=FlatStyle.Flat,BackColor=primary?accent:panel,ForeColor=primary?Color.White:ink,Cursor=Cursors.Hand,UseVisualStyleBackColor=false};b.FlatAppearance.BorderColor=primary?accent:line;b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(238,37,60):line;b.FlatAppearance.MouseDownBackColor=primary?rose:Color.FromArgb(132,35,49);b.Click+=(s,e)=>{try{action();}catch(Exception ex){Alert(ex.Message);}};return Put(b,x,y,w,h,a);}
    void Alert(string message){MessageBox.Show(this,message,"网易云播客助手",MessageBoxButtons.OK,MessageBoxIcon.Information);}
    public Desk(string path){
        root=path;queue=QueueData.Read(path);media=new Media(root);Text="网易云播客助手";StartPosition=FormStartPosition.CenterScreen;
        Font=new Font("Microsoft YaHei UI",10);ForeColor=ink;BackColor=paper;AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(1000,644);MinimumSize=new Size(916,580);
        SuspendLayout();DoubleBuffered=true;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var mark=Put(new Panel{BackColor=paper},22,17,46,46);mark.Paint+=(s,e)=>{
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var fill=new LinearGradientBrush(mark.ClientRectangle,Color.FromArgb(255,54,68),accent,65f))g.FillEllipse(fill,1,1,44,44);
            using(var pen=new Pen(Color.White,3.2f)){pen.StartCap=pen.EndCap=LineCap.Round;int[] bars={6,15,25,11,18,6};for(int i=0;i<6;i++)g.DrawLine(pen,10+5*i,23-bars[i]/2,10+5*i,23+bars[i]/2);}};
        Caption("网易云播客助手",76,12,225,36,16,true);
        var studio=Caption("W A V E   /   Q U E U E",78,44,218,20,8,true);studio.ForeColor=rose;
        Put(spectrum,302,16,240,50,Wide);spectrum.Paint+=Trace;
        signal=Caption("",556,20,144,40,10,true,AnchorStyles.Top|AnchorStyles.Right);signal.TextAlign=ContentAlignment.MiddleCenter;
        Btn("原音频文件夹",704,22,132,36,()=>OpenFolder(media.Audio),AnchorStyles.Top|AnchorStyles.Right);
        Btn("四轨文件夹",844,22,132,36,()=>OpenFolder(media.Stems),AnchorStyles.Top|AnchorStyles.Right);
        Caption("音频来源",24,74,108,26,11,true);Caption("粘贴节目或歌曲分享文本，支持批量解析",132,74,490,26,9);Caption("Ctrl + Enter",704,74,120,26,9,false,AnchorStyles.Top|AnchorStyles.Right).TextAlign=ContentAlignment.MiddleRight;
        var box=Put(new Panel{BackColor=panel},24,106,800,82,Wide);box.Paint+=(s,e)=>{using(var pen=new Pen(input.Focused?accent:line))e.Graphics.DrawRectangle(pen,0,0,box.Width-1,box.Height-1);};input.GotFocus+=(s,e)=>box.Invalidate();input.LostFocus+=(s,e)=>box.Invalidate();input.BackColor=panel;input.ForeColor=ink;
        input.Multiline=true;input.ScrollBars=ScrollBars.None;input.BorderStyle=BorderStyle.None;input.AcceptsReturn=true;input.AccessibleName="节目或歌曲链接";Put(input,36,116,776,62,Wide);input.BringToFront();
        parse=Btn("解析链接",836,106,140,38,Resolve,AnchorStyles.Top|AnchorStyles.Right,true);
        Btn("本地音频分轨",836,150,140,38,Local,AnchorStyles.Top|AnchorStyles.Right);
        auto.FlatStyle=FlatStyle.Flat;auto.ForeColor=ink;auto.Text="新任务自动分轨";auto.Checked=queue.Auto;Put(auto,24,196,152,30);auto.CheckedChanged+=(s,e)=>{queue.Auto=auto.Checked;Save();};
        Caption("分轨 CPU 线程",190,196,108,30,9);
        var threads=Caption(queue.Cpu.ToString(),332,196,30,30,10,true);threads.TextAlign=ContentAlignment.MiddleCenter;
        Btn("−",300,196,32,30,()=>{queue.Cpu=Math.Max(1,queue.Cpu-1);threads.Text=queue.Cpu.ToString();Save();});
        Btn("+",362,196,32,30,()=>{queue.Cpu=Math.Min(4,queue.Cpu+1);threads.Text=queue.Cpu.ToString();Save();});
        Caption("优先勾选关联歌曲，没有时选中节目主音频",480,196,496,30,9,false,AnchorStyles.Top|AnchorStyles.Right).TextAlign=ContentAlignment.MiddleRight;
        Caption("任务队列",24,242,110,38,13,true);summary=Caption("",137,242,320,38,9,false,Wide);
        int bx=492;foreach(var item in new[]{"上移","下移","重试","移除","清除已完成"}){string cmd=item;int w=cmd=="清除已完成"?116:84;Btn(cmd,bx,244,w,34,()=>Edit(cmd),AnchorStyles.Top|AnchorStyles.Right);bx+=w+8;}
        grid.EditMode=DataGridViewEditMode.EditProgrammatically;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.AllowUserToResizeRows=false;grid.RowHeadersVisible=false;grid.MultiSelect=false;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        grid.BackgroundColor=panel;grid.BorderStyle=BorderStyle.None;grid.GridColor=line;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.RowTemplate.Height=40;grid.ColumnHeadersHeight=36;grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(88,21,33),ForeColor=muted,Padding=new Padding(5,0,0,0),Font=new Font(Font.FontFamily,9)};
        grid.DefaultCellStyle=new DataGridViewCellStyle{BackColor=panel,ForeColor=ink,SelectionBackColor=Color.FromArgb(119,27,42),SelectionForeColor=ink,Padding=new Padding(5,0,0,0),Font=new Font(Font.FontFamily,9.5f)};
        string[] names={"序号","节目 / 歌曲","来源","时长","分轨","状态","音频信息"};int[] widths={54,250,92,72,64,116,206};
        for(int i=0;i<names.Length;i++){DataGridViewColumn c=new DataGridViewTextBoxColumn();c.HeaderText=names[i];c.Width=widths[i];c.ReadOnly=i!=4;c.SortMode=DataGridViewColumnSortMode.NotSortable;if(i==1)c.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;grid.Columns.Add(c);}
        Put(grid,24,288,952,242,Wide|AnchorStyles.Bottom);
        empty=Caption("等待添加音频\n粘贴链接解析，或选择本地文件分离人声、鼓、贝斯与其他乐器",56,350,888,96,11,false,Wide);empty.TextAlign=ContentAlignment.MiddleCenter;empty.BackColor=panel;empty.BringToFront();
        grid.CellPainting+=(s,e)=>{
            if(e.RowIndex<0||e.ColumnIndex!=4)return;
            e.PaintBackground(e.ClipBounds,true);var bounds=e.CellBounds;var g=e.Graphics;var old=g.SmoothingMode;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            bool on=Convert.ToBoolean(e.Value);int x=bounds.Left+(bounds.Width-32)/2,y=bounds.Top+(bounds.Height-18)/2;
            using(var bg=new SolidBrush(on?Color.FromArgb(247,43,64):Color.FromArgb(139,70,80)))using(var dot=new SolidBrush(on?Color.White:ink)){g.FillEllipse(bg,x,y,18,18);g.FillRectangle(bg,x+9,y,14,18);g.FillEllipse(bg,x+14,y,18,18);g.FillEllipse(dot,x+(on?17:3),y+3,12,12);}g.SmoothingMode=old;e.Handled=true;
        };
        grid.CellMouseClick+=(s,e)=>{if(e.RowIndex>=0&&e.ColumnIndex==4&&e.Button==MouseButtons.Left){var cell=grid.Rows[e.RowIndex].Cells[4];if(!cell.ReadOnly){grid.EndEdit();cell.Value=!((Track)grid.Rows[e.RowIndex].Tag).Split;}}};
        grid.SelectionChanged+=(s,e)=>{if(!painting)ShowDetail();};
        grid.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Space && Selected!=null && Selected!=active){grid.CurrentRow.Cells[4].Value=!Selected.Split;e.Handled=true;}};
        grid.CellValueChanged+=(s,e)=>{if(painting||e.ColumnIndex!=4||e.RowIndex<0)return;var row=grid.Rows[e.RowIndex];var t=row.Tag as Track;if(t==null||t==active)return;t.Split=Convert.ToBoolean(row.Cells[4].Value);if(t.State=="完成" && t.Split && !Directory.Exists(media.PathOf(t.Stems))){t.State="等待";row.Cells[5].Value=t.State;}Save();Counts();};
        grid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0 && e.ColumnIndex!=4)Locate();};
        detail=Caption("",24,536,952,36,9,false,Low|AnchorStyles.Right);detail.Click+=(s,e)=>{if(Selected!=null&&!String.IsNullOrEmpty(Selected.Error))Alert(Selected.Error);};
        Btn("定位选中结果",24,584,140,40,Locate,Low);Btn("使用说明",172,584,108,40,()=>Process.Start(Path.Combine(root,"使用说明.txt")),Low);
        run=Btn("开始队列",796,580,180,44,RunQueue,End,true);run.Font=new Font(Font.FontFamily,11,FontStyle.Bold);
        FormClosing+=(s,e)=>{if(active!=null||reading){e.Cancel=true;paused=true;Counts();detail.Text="将在当前任务结束后暂停，请稍后再关闭。";}};
        KeyPreview=true;KeyDown+=(s,e)=>{if(e.Control && e.KeyCode==Keys.Enter && !reading){e.SuppressKeyPress=true;Resolve();}};
        ResumeLayout(false);RefreshRows(null);input.Select();
    }
    void OpenFolder(string dir){Directory.CreateDirectory(dir);Process.Start(new ProcessStartInfo("explorer.exe","\""+dir+"\""){UseShellExecute=false});}
    Track Selected {get{return grid.CurrentRow==null?null:grid.CurrentRow.Tag as Track;}}
    bool Save(){try{queue.Save(root);return true;}catch(Exception e){paused=true;Alert("队列保存失败，请检查磁盘是否可写。\n"+e.Message);return false;}}
    void ShowDetail(){var t=Selected;if(t==null){detail.Text="分轨默认关闭。可逐首勾选，暂停将在当前任务结束后生效。";return;}detail.Text=String.IsNullOrEmpty(t.Error)?(t.Stems??t.Audio??(t.Local!=null?Path.GetFileName(t.Local):t.Title)):"点击查看错误  ·  "+t.Error;}
    void Locate(){var t=Selected;if(t==null)return;var dir=media.PathOf(t.Stems);var file=media.PathOf(t.Audio??t.Local);if(Directory.Exists(dir))OpenFolder(dir);else if(File.Exists(file))Process.Start("explorer.exe","/select,\""+file+"\"");else if(!String.IsNullOrEmpty(t.Error))Alert(t.Error);else detail.Text="选中的任务还没有输出文件。";}
    void Counts(){Status();summary.Text=String.Format("{0} 等待    {1} 完成    {2} 失败",queue.Jobs.Count(t=>t.State=="等待"),queue.Jobs.Count(t=>t.State=="完成"),queue.Jobs.Count(t=>t.State=="失败"));run.Text=active!=null?(paused?"取消暂停":"暂停队列"):(paused?"继续队列":"开始队列");run.BackColor=active!=null?Color.FromArgb(158,20,41):accent;}
    void RefreshRows(Track focus){painting=true;int scroll=grid.FirstDisplayedScrollingRowIndex;grid.Rows.Clear();int i=0;foreach(var t in queue.Jobs){int row=grid.Rows.Add(++i,t.Title,t.Kind,t.Time,t.Split,t.State,t.Quality??"—");var r=grid.Rows[row];r.Tag=t;r.Cells[4].ReadOnly=t==active;r.Cells[5].Style.ForeColor=t.State=="失败"?Color.FromArgb(255,143,151):(t.State=="等待"?muted:rose);r.Cells[5].ToolTipText=t.Error??t.State;if(t==focus)grid.CurrentCell=r.Cells[1];}if(scroll>=0&&scroll<grid.Rows.Count&&focus==null)grid.FirstDisplayedScrollingRowIndex=scroll;empty.Visible=i==0;painting=false;Counts();ShowDetail();}
    void Edit(string cmd){var t=Selected;if(cmd=="清除已完成"){queue.Jobs.RemoveAll(x=>x.State=="完成");t=null;}else{if(t==null||t==active)return;if(cmd=="上移"||cmd=="下移")queue.Move(t,cmd=="上移"?-1:1);else if(cmd=="移除"){queue.Jobs.Remove(t);t=null;}else if(cmd=="重试"){t.Error=null;t.State="等待";}}Save();RefreshRows(t);}
    void Add(IEnumerable<Track> tracks){int n=0,skipped=0;Track last=null;foreach(var t in tracks){if(queue.Add(t)){n++;last=t;}else skipped++;}Save();RefreshRows(last);detail.Text="已加入 "+n+" 项，跳过 "+skipped+" 项重复任务。";}
    void Local(){using(var dlg=new OpenFileDialog{Multiselect=true,Filter="音频文件|*.wav;*.mp3;*.flac;*.ogg;*.aif;*.aiff"})if(dlg.ShowDialog(this)==DialogResult.OK)Add(dlg.FileNames.Select(f=>new Track{Title=Path.GetFileNameWithoutExtension(f),Local=f,Kind="本地音频",Split=true}));}
    async void Resolve(){
        if(reading)return;var links=Catalog.Links(input.Text);if(links.Length==0){Alert("请粘贴网易云音乐单期节目、歌曲链接或节目编号。");return;}
        reading=true;parse.Enabled=false;input.ReadOnly=true;var tracks=new List<Track>();var errors=new List<string>();var failed=new List<string>();
        try{int i=0;foreach(string link in links){parse.Text="解析 "+(++i)+" / "+links.Length;try{var batch=await Task.Run(()=>Catalog.Resolve(link));tracks.AddRange(batch);}catch(Exception ex){errors.Add("第 "+i+" 条 · "+ex.Message);failed.Add(link);}}
        if(errors.Count>0)Alert(String.Join("\n",errors.Take(10)));if(tracks.Count>0){var chosen=Pick(tracks);if(chosen!=null&&chosen.Count>0){foreach(var t in chosen)t.Split=auto.Checked;Add(chosen);input.Text=String.Join(Environment.NewLine,failed);}}}
        catch(Exception ex){Alert(ex.Message);}finally{reading=false;parse.Enabled=true;parse.Text="解析链接";input.ReadOnly=false;}
    }
    List<Track> Pick(List<Track> tracks){using(var f=new Form{Text="选择音频",Font=Font,ClientSize=new Size(784,422),StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,BackColor=paper}){
        f.Icon=Icon;f.HandleCreated+=(s,e)=>Tint(f);
        var list=new DataGridView{Location=new Point(16,52),Size=new Size(752,304),BackgroundColor=panel,BorderStyle=BorderStyle.None,GridColor=line,
            EnableHeadersVisualStyles=false,ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,RowHeadersVisible=false,ColumnHeadersHeight=36,
            ColumnHeadersDefaultCellStyle=grid.ColumnHeadersDefaultCellStyle.Clone(),DefaultCellStyle=grid.DefaultCellStyle.Clone(),AllowUserToAddRows=false,
            AllowUserToDeleteRows=false,AllowUserToResizeRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,ReadOnly=true,
            CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal};
        list.RowTemplate.Height=38;var titles=new[]{"选择","音频名称","来源","时长","编号"};var widths=new[]{58,326,98,78,126};
        for(int i=0;i<titles.Length;i++)list.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=titles[i],Width=widths[i],SortMode=DataGridViewColumnSortMode.NotSortable});
        list.Columns[1].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
        list.Columns[0].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
        list.Columns[0].DefaultCellStyle.Padding=new Padding(0);
        list.Columns[0].DefaultCellStyle.ForeColor=rose;
        foreach(var t in tracks){int idx=list.Rows.Add(Catalog.Preferred(t,tracks)?"✓":"○",t.Title,t.Kind,t.Time,t.Id);list.Rows[idx].Tag=t;}
        Action<DataGridViewRow> toggle=row=>{if(row!=null)row.Cells[0].Value=(string)row.Cells[0].Value=="✓"?"○":"✓";};
        list.CellClick+=(s,e)=>{if(e.RowIndex>=0)toggle(list.Rows[e.RowIndex]);};
        list.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Space){toggle(list.CurrentRow);e.Handled=true;}};
        var ok=new StudioButton{Text="加入队列",Primary=true,Location=new Point(628,368),Size=new Size(140,40),BackColor=accent,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK};
        ok.FlatAppearance.MouseOverBackColor=Color.FromArgb(238,37,60);
        var cancel=new StudioButton{FlatStyle=FlatStyle.Flat,ForeColor=ink,BackColor=panel,Text="取消",Location=new Point(504,368),Size=new Size(112,40),DialogResult=DialogResult.Cancel};
        cancel.FlatAppearance.BorderColor=cancel.FlatAppearance.MouseOverBackColor=line;
        f.Controls.AddRange(new Control[]{list,ok,new Label{ForeColor=ink,Text="已优先勾选关联歌曲。点击任意行切换选择，想保留完整节目时请勾选主音频。",AutoSize=true,Location=new Point(16,16)},cancel});
        f.AcceptButton=ok;f.CancelButton=cancel;
        return f.ShowDialog(this)==DialogResult.OK?list.Rows.Cast<DataGridViewRow>().Where(row=>(string)row.Cells[0].Value=="✓").Select(row=>(Track)row.Tag).ToList():null;
    }}
    async void RunQueue(){if(active==null && queue.Next()==null){detail.Text="请先添加任务，或选择已完成的任务并点击重试。";return;}if(active!=null){paused=!paused;Counts();detail.Text=paused?"当前任务结束后暂停。":"已恢复队列。";return;}paused=false;while(!paused && (active=queue.Next())!=null){var t=active;var threads=queue.Cpu;t.State="准备中";t.Error=null;RefreshRows(t);if(!Save()){t.State="等待";active=null;RefreshRows(t);break;}
        var progress=new Progress<string>(v=>{if(active!=t)return;t.State=v;Status();int index=queue.Jobs.IndexOf(t);if(index>=0)grid.Rows[index].Cells[5].Value=v;detail.Text=v+"   ·   "+t.Title+(paused?"   ·   完成后暂停":"");});
        try{await Task.Run(()=>media.ProcessOne(t,threads,((IProgress<string>)progress).Report));t.State="完成";}catch(Exception ex){t.State="失败";t.Error=ex.Message;}
        active=null;Save();RefreshRows(t);
    }Counts();if(paused)detail.Text="已暂停。点击继续队列可处理其余任务。";}
}
public static class Launcher {
 [STAThread] public static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 try{string root=Application.StartupPath;foreach(string name in new[]{"ffmpeg.exe","ffprobe.exe","yt-dlp.exe"})if(!File.Exists(Path.Combine(root,"程序",name)))throw new Exception("请先将整个 ZIP 解压到一个可写的文件夹，再双击启动器。");
 using(var handle=new FileStream(Path.Combine(root,"程序","运行锁"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,1,FileOptions.DeleteOnClose))using(var form=new Desk(root))Application.Run(form);
 }catch(Exception ex){MessageBox.Show("请确认已完整解压、目录可以写入，并且没有重复启动。\n"+ex.Message,"网易云播客助手");}}
}
}
