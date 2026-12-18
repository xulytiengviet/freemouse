using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
namespace FreeMouse;
internal sealed record Command(string Kind, string Arg="") {
    public bool NeedsPoint => Kind is "move" or "left" or "right" or "double" or "up" or "down";
    internal static Command? Parse(string input) {
        var raw=input.Trim().Normalize(NormalizationForm.FormC);
        if(raw.Length>2000 || raw.Any(c=>char.IsControl(c))) return null;
        var s=raw.ToLowerInvariant();
        // Chỉ nhận các lệnh xác định; không suy đoán hành động từ câu tự do.
        if(s.StartsWith("gõ ",StringComparison.Ordinal) && raw.Length>3) return new("text",raw[3..]);
        if(s.StartsWith("phím ",StringComparison.Ordinal)) {
            var k=s[5..];
            var key=k switch {"tab"=>"Tab","mũi tên trái"=>"Left","mũi tên phải"=>"Right","mũi tên lên"=>"Up","mũi tên xuống"=>"Down","thoát"=>"Escape",_=>null};
            return key is null ? null : new("key",key);
        }
        return s switch {
            "quan sát"=>new("observe"), "dừng"=>new("stop"),
            "di chuyển"=>new("move"), "nhấp trái"=>new("left"),
            "nhấp phải"=>new("right"), "nhấp đúp"=>new("double"),
            "cuộn lên"=>new("up"), "cuộn xuống"=>new("down"), _=>null
        };
    }
    internal JsonObject Action(double? x,double? y) {
        JsonObject Point() {
            if(x is null||y is null||!double.IsFinite(x.Value)||!double.IsFinite(y.Value)||x<0||x>1||y<0||y>1)
                throw new InvalidOperationException("Chưa chọn điểm hợp lệ.");
            return new() {["point"]=new JsonObject {["x"]=x.Value,["y"]=y.Value}};
        }
        return Kind switch {
            "move"=>new(){["move"]=new JsonObject{["target"]=Point()}},
            "left" or "right" or "double"=>new(){["click"]=new JsonObject{
                ["target"]=Point(),["button"]=Kind=="right"?"right":"left",["count"]=Kind=="double"?2:1}},
            "up" or "down"=>new(){["scroll"]=new JsonObject{["target"]=Point(),["delta"]=Kind=="up"?120:-120}},
            "text"=>new(){["text"]=Arg},
            "key"=>new(){["key"]=new JsonObject{["chord"]=new JsonArray(JsonValue.Create(Arg))}},
            _=>throw new InvalidOperationException("Lệnh không phải thao tác.")
        };
    }
}
