using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
namespace FreeMouse;

internal sealed class MainForm : Form {
    readonly Label status=new(){AutoSize=true,Text="Chưa kết nối • thao tác cục bộ"};
    readonly Label pointLabel=new(){AutoSize=true,Text="Chọn điểm trên ảnh màn hình."};
    readonly TextBox command=new(){PlaceholderText="Ví dụ: quan sát, nhấp trái, gõ Xin chào",Dock=DockStyle.Fill};
    readonly PictureBox screen=new(){Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(24,32,43)};
    readonly TextBox suggestion=new(){ReadOnly=true,Multiline=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical};
    readonly Button connect=new(){Text="Kết nối lõi",AutoSize=true};
    readonly Button observe=new(){Text="Quan sát",AutoSize=true};
    readonly Button execute=new(){Text="Thực hiện một lệnh",AutoSize=true};
    readonly Button stop=new(){Text="DỪNG NGAY",AutoSize=true,BackColor=Color.DarkRed,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
    readonly Button ai=new(){Text="Gợi ý bằng BitNet (cục bộ)",AutoSize=true};
    readonly Button adopt=new(){Text="Dùng lệnh gợi ý",AutoSize=true};
    readonly Button selectExe=new(){Text="Chọn BitNet…",AutoSize=true};
    readonly Button selectModel=new(){Text="Chọn mô hình…",AutoSize=true};
    McpClient? mcp;
    CancellationTokenSource? operation;
    Snapshot? preview;
    double? px,py;
    string bitExe="",bitModel="";
    bool hotkey,closing;
    const int HotkeyId=1201;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);

    internal MainForm() {
        Text="FreeMouse — Điều khiển máy tính tiếng Việt";
        Font=new Font("Segoe UI",10);Size=new Size(1120,800);MinimumSize=new Size(760,580);
        BackColor=Color.FromArgb(246,248,250);StartPosition=FormStartPosition.CenterScreen;
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=7,Padding=new Padding(14)};
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,72));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,28));
        var title=new Label{Text="FreeMouse",Font=new Font("Segoe UI",22,FontStyle.Bold),AutoSize=true,ForeColor=Color.FromArgb(20,43,61)};
        var top=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
        top.Controls.AddRange(new Control[]{connect,observe,stop,status});
        var input=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,ColumnCount=2};
        input.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));input.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        input.Controls.Add(command,0,0);input.Controls.Add(execute,1,0);
        var hints=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
        foreach(string s in new[]{"di chuyển","nhấp trái","nhấp phải","nhấp đúp","cuộn lên","cuộn xuống","gõ "}) {
            var b=new Button{Text=s.Trim(),AutoSize=true};b.Click+=(o,e)=>{command.Text=s;command.Focus();};hints.Controls.Add(b);
        }
        hints.Controls.Add(pointLabel);
        var tools=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true};tools.Controls.AddRange(new Control[]{selectExe,selectModel,ai,adopt});
        var help=new Label{Text="Ảnh và lệnh chỉ ở PC • Ctrl+Alt+F12 hoặc Esc hai lần để dừng • BitNet chỉ gợi ý, không tự bấm.",AutoSize=true};
        var bottom=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3};
        bottom.RowStyles.Add(new RowStyle(SizeType.AutoSize));bottom.RowStyles.Add(new RowStyle(SizeType.AutoSize));bottom.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        bottom.Controls.Add(tools,0,0);bottom.Controls.Add(help,0,1);bottom.Controls.Add(suggestion,0,2);
        layout.Controls.Add(title,0,0);layout.Controls.Add(top,0,1);layout.Controls.Add(screen,0,2);
        layout.Controls.Add(hints,0,3);layout.Controls.Add(input,0,4);layout.Controls.Add(new Label{Text="Trợ giúp suy luận (tùy chọn)",AutoSize=true},0,5);layout.Controls.Add(bottom,0,6);
        Controls.Add(layout);
        connect.Click+=async(_,_)=>await Run(Connect);
        observe.Click+=async(_,_)=>await Run(Capture);
        execute.Click+=async(_,_)=>await Execute();
        stop.Click+=async(_,_)=>await Stop();
        ai.Click+=async(_,_)=>await Run(Suggest);
        adopt.Click+=(_,_)=>{if(Command.Parse(suggestion.Text)!=null)command.Text=suggestion.Text.Trim();else status.Text="Gợi ý không phải một lệnh hợp lệ; hãy kiểm tra và sửa bằng tay.";};
        selectExe.Click+=(_,_)=>SelectFile(true);selectModel.Click+=(_,_)=>SelectFile(false);
        screen.MouseDown+=(_,e)=>SelectPoint(e.Location);
        screen.Paint+=(_,e)=>{if(px is double x&&py is double y&&ImageRect() is Rectangle r) {
            int cx=r.X+(int)(x*r.Width),cy=r.Y+(int)(y*r.Height);
            using var pen=new Pen(Color.OrangeRed,2);e.Graphics.DrawEllipse(pen,cx-8,cy-8,16,16);
        }};
        Shown+=(_,_)=>{
            hotkey=RegisterHotKey(Handle,HotkeyId,0x0001|0x0002|0x4000,0x7B);
            if(!hotkey) status.Text="Không đăng ký được phím dừng toàn cục; khóa mọi thao tác.";
            RefreshControls();
        };
        FormClosing+=async(_,e)=>{
            if(closing)return;
            e.Cancel=true; closing=true; Enabled=false;
            await Stop();
            if(mcp!=null) await mcp.DisposeAsync();
            if(hotkey)UnregisterHotKey(Handle,HotkeyId);
            screen.Image?.Dispose(); Close();
        };
        RefreshControls();
    }

    protected override void WndProc(ref Message m) {
        if(m.Msg==0x0312&&m.WParam.ToInt32()==HotkeyId) _=Stop();
        base.WndProc(ref m);
    }
    void RefreshControls() {
        bool idle=operation==null&&!closing;
        connect.Enabled=idle;observe.Enabled=idle&&mcp!=null;
        execute.Enabled=idle&&mcp!=null&&hotkey;
        ai.Enabled=idle&&bitExe!=""&&bitModel!="";
        selectExe.Enabled=selectModel.Enabled=adopt.Enabled=idle;
    }
    async Task Run(Func<CancellationToken,Task> body) {
        if(operation!=null||closing)return;
        var local=new CancellationTokenSource();operation=local;RefreshControls();
        try {await body(local.Token);}
        catch(OperationCanceledException){status.Text="Đã dừng hoặc hết thời hạn.";}
        catch(Exception ex) {
            status.Text=ex is InvalidOperationException?ex.Message:"Không hoàn tất thao tác. Kiểm tra lõi và thử lại.";
            if(mcp!=null)try{await mcp.Call("session_stop",null,CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(3));}catch{}
        } finally {if(!closing){Show();WindowState=FormWindowState.Normal;}operation=null;local.Dispose();RefreshControls();}
    }
    async Task Connect(CancellationToken ct) {
        if(NativeGate.fm_selftest()!=1)throw new InvalidOperationException("Lõi CDCABI không đạt tự kiểm tra.");
        if(mcp!=null){await mcp.DisposeAsync();mcp=null;}
        var client=new McpClient();
        try {await client.Init(ct);await client.Call("session_stop",null,ct);mcp=client;}
        catch {await client.DisposeAsync();throw;}
        ClearPreview();status.Text="Đã kết nối CDCABI + DeskDive • đang dừng";
    }
    async Task Stop() {
        operation?.Cancel();
        ClearPreview();
        status.Text="Đang yêu cầu dừng…";
        if(mcp!=null)try {
            await mcp.Call("session_stop",null,CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(3));
            status.Text="Đã dừng và giải phóng thao tác.";
        } catch {status.Text="Chưa xác nhận dừng. Nhấn Esc hai lần; đóng lõi nếu cần.";}
        else status.Text="Đã dừng.";
        if(!closing){Show();WindowState=FormWindowState.Normal;}
    }
    async Task HideForCapture(CancellationToken ct) {
        WindowState=FormWindowState.Minimized;Hide();
        await Task.Delay(1400,ct);ct.ThrowIfCancellationRequested();
    }
    async Task Capture(CancellationToken ct) {
        if(mcp is null)return;
        status.Text="Thu nhỏ để chụp màn hình…";
        await HideForCapture(ct);
        var r=await mcp.Call("session_resume",null,ct);
        int ready=r["structuredContent"]?["state"]?.GetValue<string>()=="ready"?1:0;
        if(NativeGate.fm_gate(0,ready,0,0,0)!=0)throw new InvalidOperationException("Phiên chưa sẵn sàng.");
        var snap=await mcp.Observe(ct);
        await mcp.Call("session_stop",null,ct);
        ct.ThrowIfCancellationRequested();
        SetPreview(snap);
        status.Text="Đã quan sát. Chọn điểm đích nếu cần.";
    }
    void ClearPreview(){preview=null;px=py=null;var old=screen.Image;screen.Image=null;old?.Dispose();pointLabel.Text="Chọn điểm trên ảnh màn hình.";screen.Invalidate();}
    void SetPreview(Snapshot snap){ClearPreview();preview=snap;screen.Image=snap.Bitmap();}
    Rectangle? ImageRect() {
        if(screen.Image is not Image image||screen.ClientSize.Width<=0||screen.ClientSize.Height<=0)return null;
        double scale=Math.Min((double)screen.Width/image.Width,(double)screen.Height/image.Height);
        int w=(int)(image.Width*scale),h=(int)(image.Height*scale);
        return new Rectangle((screen.Width-w)/2,(screen.Height-h)/2,w,h);
    }
    void SelectPoint(Point p) {
        if(operation!=null||ImageRect() is not Rectangle r||!r.Contains(p))return;
        px=(p.X-r.X+.5)/r.Width;py=(p.Y-r.Y+.5)/r.Height;
        pointLabel.Text=$"Điểm đã chọn: {px:P1}, {py:P1}";screen.Invalidate();
    }
    async Task Execute() {
        var cmd=Command.Parse(command.Text);
        if(cmd is null){status.Text="Lệnh chưa được hỗ trợ. Chọn một lệnh tiếng Việt có sẵn.";return;}
        if(cmd.Kind=="observe"){await Run(Capture);return;}
        if(cmd.Kind=="stop"){await Stop();return;}
        if(mcp is null||!hotkey||preview is null){status.Text="Cần kết nối, quan sát và phím dừng toàn cục trước.";return;}
        if(cmd.NeedsPoint&&(px is null||py is null)){status.Text="Chọn điểm trên ảnh trước.";return;}
        var before=preview;var act=cmd.Action(px,py);
        if(MessageBox.Show(this,"Thực hiện đúng một lệnh: "+command.Text+"?\nMàn hình thay đổi sẽ tự hủy. Không thực hiện thao tác nhạy cảm khi chưa kiểm tra đích.",
            "Xác nhận tại PC",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
        await Run(async ct=>{
            var client=mcp??throw new InvalidOperationException("Lõi chưa kết nối.");
            await HideForCapture(ct);
            var r=await client.Call("session_resume",null,ct);
            int ready=r["structuredContent"]?["state"]?.GetValue<string>()=="ready"?1:0;
            if(NativeGate.fm_gate(0,ready,0,0,ct.IsCancellationRequested?1:0)!=0)throw new InvalidOperationException("Phiên chưa sẵn sàng.");
            var current=await client.Observe(ct);
            int fresh=before.SameScene(current)?1:0;
            // Nếu DeskDive review, headless không xác nhận được: fail-closed, dừng phiên.
            if(NativeGate.fm_gate(1,ready,fresh,1,ct.IsCancellationRequested?1:0)!=1){
                await client.Call("session_stop",null,ct);SetPreview(current);
                status.Text="Ảnh/cửa sổ đã thay đổi. Hủy lệnh; chọn lại điểm.";return;
            }
            ct.ThrowIfCancellationRequested();
            var watch=Stopwatch.StartNew();
            var result=await client.Call("desktop_act",new(){["envelope"]=current.Envelope,["action"]=act},ct);
            watch.Stop();
            string? state=result["structuredContent"]?["status"]?.GetValue<string>();
            await client.Call("session_stop",null,ct);
            ClearPreview();
            status.Text=state is "executed" or "verified"?$"Lõi báo đã xử lý • RPC {watch.ElapsedMilliseconds} ms. Chụp lại để kiểm tra.":"Lệnh không được thực hiện hoặc cần xác nhận bổ sung.";
        });
    }
    void SelectFile(bool exe) {
        using var d=new OpenFileDialog{Title=exe?"Chọn llama-cli.exe chính thức":"Chọn mô hình BitNet GGUF đã xác minh",Filter=exe?"Chương trình|*.exe":"Mô hình|*.gguf"};
        if(d.ShowDialog(this)!=DialogResult.OK)return;
        if(exe){bitExe=d.FileName;selectExe.Text="Đã chọn BitNet";}else{bitModel=d.FileName;selectModel.Text="Đã chọn mô hình";}
        RefreshControls();
    }
    async Task Suggest(CancellationToken ct) {
        if(MessageBox.Show(this,"Chỉ chạy chương trình BitNet mà bạn đã xác minh nguồn gốc. Không gửi ảnh hoặc thực thi gợi ý. Tiếp tục?",
           "Suy luận cục bộ",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
        status.Text="Đang kiểm tra mô hình và suy luận…";
        var r=await BitNet.Suggest(bitExe,bitModel,command.Text,ct);
        suggestion.Text=r.Text;status.Text=$"BitNet báo sinh token • {r.Ms} ms (gồm nạp mô hình). Gợi ý không tự chạy.";
    }
}
