#include "fm_gate.h"
#include "cdcabi.h"

static bool supported() {
    return cdc_is_compatible(0x00000200u, CDC_CAP_T5 | CDC_CAP_DOT_I8 | CDC_CAP_PACKED_MATVEC) == 1;
}
static bool binary(int32_t x) { return x == 0 || x == 1; }

extern "C" int32_t fm_gate(int32_t mode, int32_t ready, int32_t fresh, int32_t consent, int32_t stop) {
    if (!supported() || !binary(mode) || !binary(ready) || !binary(fresh) ||
        !binary(consent) || !binary(stop) || stop || !ready) return -1;
    if (mode == 0) return 0;
    // Ba bit bằng chứng (+1/-1) được tích với trọng số trit; thiếu một điều kiện thì không đạt 3.
    // Bit dừng được kiểm tra riêng, không cho điểm số vượt quyền.
    const int8_t x[5] = {1, int8_t(fresh ? 1 : -1), int8_t(consent ? 1 : -1), 0, 0};
    const int8_t w[5] = {1,1,1,0,0};
    uint8_t packed[1] = {};
    int32_t score = 0;
    if (cdc_t5_pack(w, 5, packed, sizeof packed) != CDC_OK ||
        cdc_t5_matvec_i8(x, packed, sizeof packed, 1, 5, &score, 1) != CDC_OK) return -1;
    return score == 3 && fresh && consent ? 1 : -1;
}
extern "C" uint32_t fm_cdc_interface() { return cdc_get_interface_version(); }
extern "C" uint64_t fm_cdc_capabilities() { return cdc_get_capabilities(); }
extern "C" int32_t fm_selftest() {
    if (!supported()) return 0;
    // Base27 + CRT108 + T5 đều gọi đúng ABI gốc; không tự định nghĩa lại bảng chữ.
    for (int c = 'a'; c <= 'z'+1; ++c) {
        uint8_t ch = c == 'z'+1 ? uint8_t(' ') : uint8_t(c), out = 0;
        int8_t t[3] = {};
        if (cdc_b27_encode(ch,t) || cdc_b27_decode(t,&out) || ch != out) return 0;
    }
    for (int x=0; x<108; ++x) {
        uint8_t a=0,b=0,y=0;
        if (cdc_crt_split(uint8_t(x),&a,&b) || cdc_crt_join(a,b,&y) || y!=x) return 0;
    }
    for (int i=0; i<32; ++i) {
        int mode=i&1,ready=(i>>1)&1,fresh=(i>>2)&1,consent=(i>>3)&1,stop=(i>>4)&1;
        int expected=stop||!ready ? -1 : !mode ? 0 : fresh&&consent ? 1 : -1;
        if (fm_gate(mode,ready,fresh,consent,stop)!=expected) return 0;
    }
    return fm_gate(2,1,1,1,0)==-1 && fm_gate(1,1,1,1,2)==-1;
}
