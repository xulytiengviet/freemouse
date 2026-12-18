using System.Runtime.InteropServices;
namespace FreeMouse;
internal static class NativeGate {
    [DllImport("freemouse_native", CallingConvention=CallingConvention.Cdecl, ExactSpelling=true)]
    internal static extern int fm_gate(int mode,int ready,int fresh,int consent,int stop);
    [DllImport("freemouse_native", CallingConvention=CallingConvention.Cdecl, ExactSpelling=true)]
    internal static extern int fm_selftest();
    [DllImport("freemouse_native", CallingConvention=CallingConvention.Cdecl, ExactSpelling=true)]
    internal static extern uint fm_cdc_interface();
}
