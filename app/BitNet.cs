using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
namespace FreeMouse;
internal static class BitNet {
    const string OfficialHash="4221b252fdd5fd25e15847adfeb5ee88886506ba50b8a34548374492884c2162";
    internal static async Task<(string Text,long Ms)> Suggest(string exe,string model,string question,CancellationToken ct) {
        if(!File.Exists(exe)||!File.Exists(model)||question.Length is <1 or >1000 || question.Contains('\0'))
            throw new InvalidOperationException("Thiếu tệp BitNet, mô hình hoặc yêu cầu hợp lệ.");
        // Không tải mô hình, không tự chạy tệp nhận qua mạng; người dùng chọn binary đã xác minh.
        using(var f=File.OpenRead(model)) {
            var head=new byte[4];
            if(await f.ReadAsync(head,ct)!=4||Encoding.ASCII.GetString(head)!="GGUF")
                throw new InvalidOperationException("Tệp mô hình không phải GGUF.");
            f.Position=0;
            string sha=Convert.ToHexString(await SHA256.HashDataAsync(f,ct));
            if(!sha.Equals(OfficialHash,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Mô hình không khớp SHA-256 của checkpoint BitNet đã ghim.");
        }
        var si=new ProcessStartInfo(Path.GetFullPath(exe)){UseShellExecute=false,CreateNoWindow=true,
            WorkingDirectory=Path.GetDirectoryName(Path.GetFullPath(exe))!,
            RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,
            StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        string prompt="Chỉ trả lời bằng tiếng Việt. Gợi ý một thao tác trong danh sách: quan sát, di chuyển, nhấp trái, nhấp phải, nhấp đúp, cuộn lên, cuộn xuống, gõ nội dung, dừng. Không được thực thi. Yêu cầu: "+question;
        foreach(var a in new[]{"-m",Path.GetFullPath(model),"-n","64","-t",Math.Clamp(Environment.ProcessorCount/2,1,8).ToString(),
            "-c","512","-b","32","-ub","32","-p",prompt,"-ngl","0","--temp","0","--no-conversation",
            "--no-display-prompt","--no-warmup","--log-verbosity","4"}) si.ArgumentList.Add(a);
        using var p=Process.Start(si)??throw new InvalidOperationException("Không chạy được BitNet.");
        p.StandardInput.Close();
        var watch=Stopwatch.StartNew();
        var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);limit.CancelAfter(TimeSpan.FromMinutes(5));
        try {await p.WaitForExitAsync(limit.Token);}
        catch {try{p.Kill(entireProcessTree:true);await p.WaitForExitAsync();}catch{} throw;}
        var output=await stdout;var log=await stderr;
        bool decode=Regex.Matches(log,@"(?m)^.*?:\s*eval time\s*=.*?/\s*(\d+)\s*runs?\b")
            .Cast<Match>().Any(m=>int.TryParse(m.Groups[1].Value,out int n)&&n>0);
        if(p.ExitCode!=0||!decode||string.IsNullOrWhiteSpace(output))
            throw new InvalidOperationException("BitNet chưa có bằng chứng sinh token hợp lệ.");
        return(output.Trim(),watch.ElapsedMilliseconds);
    }
}
