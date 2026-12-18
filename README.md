# FreeMouse 0.1.0 — Trợ lý thao tác Windows bằng tiếng Việt

**Long Ngo · PC Windows 10/11 x64 · bản ứng viên kỹ thuật, chưa phát hành.**

FreeMouse tái sử dụng DeskDive nguyên bản qua MCP stdio, thêm giao diện WinForms Quốc ngữ, lõi C/C++ CDCABI xử lý cổng an toàn tam phân và kết nối tùy chọn với Microsoft BitNet.cpp chạy CPU. Không dùng Electron, không cần tài khoản mạng ở chế độ cơ bản. Không phải trình điều khiển cấp nhân, không cần quyền quản trị.

## Kiến trúc

```text
Lệnh Quốc ngữ UTF-8 / ảnh chụp / chọn điểm
                 │
        WinForms .NET 8 x64
       │                   │
       │             BitNet.cpp (tùy chọn)
       │             GGUF I2_S → gợi ý văn bản
       │             không có quyền điều khiển
       ▼
 C/C++ + CDCABI T5: - / 0 / +
       │ -1 từ chối • 0 quan sát • +1 một hành động
       ▼
 DeskDive MCP nội bộ (Rust nguyên bản, Win32/GDI/SendInput)
       │
       ▼
 Windows: ảnh, chuột, Unicode, phím; kiểm tra và dừng phiên
```

- Không nhân bản lõi Win32 DeskDive, không giả lập BitNet, không chuyển tùy ý mã UTF-8 sang Base27. CDCABI dùng nguyên hàm B27/CRT/T5; ngôn ngữ giao diện là chữ Quốc ngữ có dấu. T5 và I2_S GGUF là **hai ABI khác nhau**.
- Cửa sổ FreeMouse bằng tiếng Việt; tên thư viện, giao thức JSON-RPC, mã kỹ thuật, đầu ra mô hình bên thứ ba và CLI DeskDive nguyên bản không thuộc phạm vi dịch giao diện này.
- Bộ trit là cổng logic tất định, không phải mô hình học sâu. Chỉ hành động khi phiên sẵn sàng, ảnh mới trùng ảnh đã duyệt, người dùng xác nhận, chưa dừng. Nếu một điều kiện thiếu thì chặn.

## Cài đặt từ mã nguồn trên PC

Yêu cầu Windows 10/11 x64, Git, Visual Studio 2022 Build Tools (C++ Desktop và CMake), Rust stable >= 1.89 với target MSVC x64, .NET SDK 8.0. Bản chạy framework-dependent cần .NET Desktop Runtime 8 x64. BitNet tùy chọn; không cần Python nếu chỉ dùng chế độ cơ bản.

Mở Developer PowerShell của Visual Studio 2022. Sau khi xác nhận quyền sử dụng CDCABI cục bộ:

```powershell
git clone https://github.com/xulytiengviet/freemouse.git
cd freemouse
./scripts/build-windows.ps1 -LocalRights
./dist/FreeMouse/FreeMouse.exe
```

Tập lệnh kiểm tra commit đã ghim, biên dịch DeskDive trực tiếp từ nguồn bằng cargo, biên dịch thư viện C/C++ bằng CMake và kiểm thử WinForms. Không tải mô hình, không phát hành DLL công khai. Lần biên dịch đầu phải tải phụ thuộc; khi chạy cơ bản không cần mạng.

## Cách dùng

1. **Kết nối lõi** — tự kiểm tra CDCABI và giao thức MCP, mặc định ở trạng thái dừng.
2. **Quan sát** — FreeMouse ẩn khoảng 1,4 giây để chụp màn hình đích. Chọn điểm trên ảnh nếu cần.
3. Nhập lệnh: `di chuyển`, `nhấp trái`, `nhấp phải`, `nhấp đúp`, `cuộn lên`, `cuộn xuống`, `gõ Xin chào Việt Nam`, `phím tab`, `phím mũi tên lên`, `quan sát`, `dừng`.
4. **Thực hiện một lệnh** — phải xác nhận bằng giao diện trên PC; FreeMouse ẩn, chụp lần nữa, so sánh chính xác ảnh và hình học trước khi gửi envelope mới. Nếu cửa sổ/ảnh thay đổi (video, đồng hồ, con trỏ nếu xuất hiện, v.v.), tự hủy. Quan sát và chọn lại. Mỗi lần chỉ gửi một thao tác; không chạy chuỗi lệnh tự động.
5. **Dừng ngay** hoặc Ctrl+Alt+F12 (toàn cục). DeskDive giữ cơ chế Esc hai lần, giành quyền bằng chuột/bàn phím và khóa xem xét. Không xác nhận được review ở chế độ headless thì hủy, không vượt qua.

Không mở terminal hoặc ứng dụng nhạy cảm để thử nghiệm; kiểm thử bằng Notepad và một cửa sổ tĩnh. Không dùng trên màn hình đăng nhập hoặc ứng dụng chạy nâng quyền. Không ghi ảnh/lệnh lên đĩa; ảnh giữ trong bộ nhớ đến khi thay thế/dừng; clipboard, microphone và tài khoản mạng không được bật theo mặc định. Dữ liệu mà người dùng chủ động gõ do ứng dụng đích xử lý.

## BitNet.cpp chạy CPU (tùy chọn)

Dùng nguồn [Microsoft BitNet](https://github.com/microsoft/BitNet/tree/0b341e582afbf9e1011f24744b554c96a3477eb5), cùng pin checkpoint của CDCABI. Tải thủ công checkpoint chính thức [BitNet b1.58 2B 4T I2_S](https://huggingface.co/microsoft/bitnet-b1.58-2B-4T-gguf/tree/29f884c2aefd035cd498fa0750b7781e6f269032) sau khi xác nhận giấy phép và dung lượng. Không gói trọng số vào FreeMouse. SHA-256 bắt buộc nằm trong `upstream.lock.json`.

Cài phụ thuộc build Python/Clang theo hướng dẫn Microsoft, sau đó chạy trong Developer PowerShell:

```powershell
./scripts/prepare-bitnet.ps1 -ModelFile 'D:\Models\ggml-model-i2_s.gguf'
```

Chọn `llama-cli.exe` **do bạn tự xây dựng hoặc đã xác minh**, chọn tệp GGUF, nhập yêu cầu và nhấn **Gợi ý bằng BitNet**. Mô hình chỉ nhận văn bản, không nhận ảnh; UI không gọi hành động từ kết quả chưa kiểm duyệt. Chỉ dùng gợi ý khi parser nhận một lệnh chính xác, vẫn phải chọn đích và xác nhận. Bộ sinh phải thực sự có decode eval > 0, không coi log khởi động là suy luận thành công.

Tốc độ BitNet phụ thuộc CPU/RAM, nạp mô hình và tokenizer. Adapter sinh ngắn, GPU layers = 0, có giới hạn 5 phút và dừng được. Kiểm tra hash ở mỗi lần suy luận, khởi động CLI mới; chưa dùng server persistent/KV-cache. Không tuyên bố phản hồi LLM tức thì hoặc có thị giác từ checkpoint này.

## Tiến độ và nghiệm thu

| Hạng mục | Trạng thái |
|---|---|
| Lõi native T5 + B27/CRT108 tự kiểm tra | PASS trên Linux (kiểm tra nguồn đã ghim) |
| WinForms C# + MCP client + build Win x64 | Có mã nguồn, cần CI và thử PC |
| Quan sát, chọn điểm, lệnh tiếng Việt, dừng | Có triển khai, cần nghiệm thu desktop Windows thật |
| BitNet CPU I2_S adapter | Có triển khai, cần mô hình/exe thật và decode thực tế |
| Voice, mô hình thị giác tự tìm đích, điều khiển nhiều bước | Chưa tích hợp vào WinForms; upstream DeskDive vẫn có cơ chế riêng |
| 100% câu trả lời tiếng Việt của LLM | Chưa đo chất lượng, không bảo đảm |
| Phát hành EXE / ký số / cấp phép CDCABI | Chưa phát hành; cần phê duyệt quyền phân phối và Windows runtime |

Xem [tài liệu nghiệm thu](docs/NGHIEM-THU.md), [nguồn ghim](upstream.lock.json), [ghi công](THIRD_PARTY.md) và [CI](.github/workflows/kiem-thu.yml). Các con số benchmark DeskDive Linux/RTX không được gán cho FreeMouse Windows.

