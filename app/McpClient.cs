using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
namespace FreeMouse;

internal sealed class McpClient : IAsyncDisposable {
    readonly Process p;
    readonly SemaphoreSlim writer = new(1,1);
    readonly ConcurrentDictionary<long,TaskCompletionSource<JsonObject>> pending = new();
    long next;
    volatile bool closed;
    internal McpClient() {
        string path=Path.Combine(AppContext.BaseDirectory,"deskdive.exe");
        if(!File.Exists(path)) throw new InvalidOperationException("Thiếu lõi DeskDive. Hãy chạy tập lệnh biên dịch.");
        var si=new ProcessStartInfo(path) {
            WorkingDirectory=AppContext.BaseDirectory, UseShellExecute=false, CreateNoWindow=true,
            RedirectStandardInput=true, RedirectStandardOutput=true, RedirectStandardError=true,
            StandardInputEncoding=new UTF8Encoding(false), StandardOutputEncoding=Encoding.UTF8,
            StandardErrorEncoding=Encoding.UTF8
        };
        // MCP mặc định: brain/speech disabled, direct motor, OS verify. Không gửi ảnh lên mạng.
        si.ArgumentList.Add("mcp"); si.ArgumentList.Add("--headless");
        p=Process.Start(si)??throw new InvalidOperationException("Không khởi động được lõi.");
        _=Task.Run(ReadLoop);
        _=Task.Run(async()=>{try {while(await p.StandardError.ReadLineAsync()!=null){} }catch{}});
    }
    async Task ReadLoop() {
        try {
            while(await p.StandardOutput.ReadLineAsync() is string line) {
                var msg=JsonNode.Parse(line) as JsonObject;
                if(msg?["id"] is JsonValue id && id.TryGetValue<long>(out long n) && pending.TryRemove(n,out var tcs))
                    tcs.TrySetResult(msg);
            }
        } catch {} finally {
            closed=true;
            foreach(var pair in pending) pair.Value.TrySetException(new InvalidOperationException("Mất kết nối lõi."));
        }
    }
    async Task<JsonObject> Request(string method,JsonObject parameters,CancellationToken ct) {
        if(closed) throw new InvalidOperationException("Lõi đã ngắt.");
        long id=Interlocked.Increment(ref next);
        var tcs=new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
        pending[id]=tcs;
        try {
            var request=new JsonObject{["jsonrpc"]="2.0",["id"]=id,["method"]=method,["params"]=parameters};
            await writer.WaitAsync(ct).ConfigureAwait(false);
            try {
                ct.ThrowIfCancellationRequested();
                await p.StandardInput.WriteLineAsync(request.ToJsonString()).ConfigureAwait(false);
                await p.StandardInput.FlushAsync().ConfigureAwait(false);
            } finally {writer.Release();}
            var response=await tcs.Task.WaitAsync(TimeSpan.FromSeconds(20),ct).ConfigureAwait(false);
            if(response["error"] is JsonObject e) {
                int code=e["code"]?.GetValue<int>()??0;
                throw new InvalidOperationException(code==-32001?"Phiên đang dừng hoặc cần xác nhận an toàn.":"Lõi từ chối yêu cầu (mã "+code+").");
            }
            return response["result"] as JsonObject??throw new InvalidOperationException("Phản hồi lõi không hợp lệ.");
        } finally { pending.TryRemove(id,out _); }
    }
    internal async Task Init(CancellationToken ct) {
        await Request("initialize",new(){["protocolVersion"]="2025-06-18",["capabilities"]=new JsonObject(),
            ["clientInfo"]=new JsonObject{["name"]="FreeMouse",["version"]="0.1.0"}},ct);
        var defs=await Request("tools/list",new(),ct);
        var names=(defs["tools"] as JsonArray)?.Select(x=>x?["name"]?.GetValue<string>()).ToHashSet();
        if(names is null || !new[]{"desktop_observe","desktop_act","session_status","session_resume","session_stop"}.All(names.Contains))
            throw new InvalidOperationException("Lõi DeskDive không có đúng giao diện yêu cầu.");
    }
    internal async Task<JsonObject> Call(string name,JsonObject? args,CancellationToken ct) {
        var r=await Request("tools/call",new(){["name"]=name,["arguments"]=args??new JsonObject()},ct);
        if(r["isError"]?.GetValue<bool>()==true) throw new InvalidOperationException("Thao tác bị lõi từ chối.");
        return r;
    }
    internal async Task<Snapshot> Observe(CancellationToken ct) {
        var r=await Call("desktop_observe",new(){["max_size"]=new JsonArray(1920,1080)},ct);
        var content=r["content"] as JsonArray??throw new InvalidOperationException("Thiếu ảnh màn hình.");
        var metaBlock=content.FirstOrDefault(x=>x?["type"]?.GetValue<string>()=="text");
        var imageBlock=content.FirstOrDefault(x=>x?["type"]?.GetValue<string>()=="image");
        var meta=JsonNode.Parse(metaBlock?["text"]?.GetValue<string>()??"") as JsonObject??throw new InvalidOperationException("Thiếu thông tin màn hình.");
        var data=Convert.FromBase64String(imageBlock?["data"]?.GetValue<string>()??"");
        if(data.Length==0||data.Length>24*1024*1024||meta["envelope"] is not JsonObject)
            throw new InvalidOperationException("Ảnh hoặc định danh màn hình không hợp lệ.");
        return new(meta,data);
    }
    public async ValueTask DisposeAsync() {
        // Yêu cầu dừng trước khi đóng STDIN. DeskDive sẽ giải phóng phiên khi EOF.
        try {await Call("session_stop",null,CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));}catch{}
        closed=true;
        try {p.StandardInput.Close(); await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3));}
        catch {try {p.Kill(entireProcessTree:true);}catch{}}
        p.Dispose();
    }
}
internal sealed record Snapshot(JsonObject Meta,byte[] Png) {
    internal JsonNode Envelope=>Meta["envelope"]!.DeepClone();
    internal Bitmap Bitmap() {using var ms=new MemoryStream(Png);using var img=Image.FromStream(ms);return new Bitmap(img);}
    internal bool SameScene(Snapshot other) {
        // Không dựa riêng vào tọa độ. Ảnh, cửa sổ, màn hình và kích thước phải trùng.
        foreach(var key in new[]{"bounds","monitors","active_window","width","height"})
            if(!JsonNode.DeepEquals(Meta[key],other.Meta[key])) return false;
        return Png.AsSpan().SequenceEqual(other.Png);
    }
}
