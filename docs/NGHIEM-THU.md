# Nghiệm thu FreeMouse 0.1.0

## Kiểm thử cục bộ ngày 18/12/2026

- Native: GCC/G++ 14.2 trên Linux, tối ưu -O3. Biên dịch `src/cdcabi.c` từ upstream pin trong manifest, link với `native/fm_gate.cpp`.
- 27 mã Base27 round-trip, 108 CRT108 round-trip, toàn bộ 32 tổ hợp điều kiện cổng và hai đầu vào sai: PASS.
- 1.000.000 lần gọi gate; số trung bình 22,9 ns/lần trong môi trường kiểm thử này. Chỉ là thời gian hàm native tối ưu (không IPC, không giao diện, không màn hình, không LLM). Không suy rộng sang PC của người dùng.
- WinForms/DeskDive Windows, mô hình BitNet thật: chưa chạy ở môi trường hiện tại. Không cấp điểm audit PC.

## Kịch bản cần PC Windows 10/11 thật

1. Build và chạy tự kiểm tra; xác nhận ABI 512, công cụ MCP yêu cầu, thử không mạng.
2. Notepad với nội dung tĩnh: quan sát, chọn điểm, di chuyển, nhấp, gõ Quốc ngữ; chụp lại xem kết quả. Thử từng màn hình, DPI 100/150/200%, độ phân giải 1080p/4K.
3. Đổi cửa sổ hoặc ảnh giữa hai lần chụp: thao tác không được gửi. Hủy hộp xác nhận, đóng chương trình, dừng khi đang đếm, dừng khi đang RPC, nhấn Esc hai lần, mất tiến trình con, thất bại đăng ký hotkey: không thực hiện thêm thao tác.
4. Review của DeskDive không thể được xác nhận bằng MCP headless: hủy và không thay thế cổng upstream. Thử văn bản/chord bị từ chối.
5. BitNet: kiểm tra executable của checkout pin, hash GGUF, sai hash phải chặn; chạy câu tiếng Việt, lưu evidence decode count, đo thời gian nạp/hash, TTFT, tokens/s, peak RAM, chất lượng 100 câu lệnh, tỷ lệ bỏ qua. Kết quả không hợp lệ phải giữ nguyên ở vùng gợi ý, không thực thi.
6. Kiểm tra quyền chạy chuẩn user, không mạng, không lưu ảnh, không khóa các ứng dụng nâng quyền. Đo thời gian p50/p95 của capture và chuột với ít nhất 100 mẫu; đo dừng dưới tải. Không dựa vào benchmark upstream.

## Mục tiêu kỹ thuật chưa nghiệm thu (không phải kết quả)

| Chỉ tiêu | Mục tiêu |
|---|---|
| Cổng native | p95 < 1 ms |
| Chụp ảnh 1080p | p95 < 30 ms |
| RPC hành động trực tiếp sau xác nhận | p95 < 100 ms, không tính thời gian chờ ổn định ảnh |
| Dừng | p95 < 100 ms |
| Câu lệnh tiếng Việt xác định | 100% bộ test đã định nghĩa |
| LLM | đo riêng cold/warm; chọn model sau khi đo máy PC |

Kho chưa có chứng nhận độc lập, chưa có installer/EXE công bố. Chỉ coi hoàn thành khi evidence CI + desktop thật + quyền phát hành đạt.

Kiểm tra lại AddressSanitizer + UndefinedBehaviorSanitizer: PASS khi tắt LeakSanitizer (môi trường ptrace không hỗ trợ LSan); UBSan riêng: PASS. Không có kiểm thử leak claim.
