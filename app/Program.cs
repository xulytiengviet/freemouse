namespace FreeMouse;
internal static class Program {
    [STAThread]
    static int Main(string[] args) {
        if(args.SequenceEqual(new[]{"--self-test"})) {
            try {
                if(NativeGate.fm_selftest()!=1 || NativeGate.fm_cdc_interface()!=512) return 1;
                if(Command.Parse("  NHẤP TRÁI ")?.Kind!="left" || Command.Parse("gõ Việt Nam")?.Arg!="Việt Nam" ||
                    Command.Parse("xóa tất cả")!=null || Command.Parse("phím Enter")!=null) return 2;
                if(Command.Parse("nhấp trái")!.Action(.25,.5)["click"]?["count"]?.GetValue<int>()!=1) return 3;
                if(Command.Parse("gõ Đà Nẵng")!.Action(null,null)["text"]?.GetValue<string>()!="Đà Nẵng") return 4;
                return 0;
            } catch { return 5; }
        }
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        return 0;
    }
}
