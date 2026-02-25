# Zapret DPI Bypass Wrapper

Ứng dụng GUI (WPF / C#) bao bọc công cụ [Zapret](https://github.com/bol-van/zapret) để vượt qua hệ thống kiểm duyệt DPI của nhà mạng trên Windows.

## Tính năng

- **Cấu hình trực quan:** Thiết lập các thông số bypass DPI (IPv4/IPv6, cổng TCP/UDP, fake UDP, autohostlist) qua giao diện đồ họa
- **BlockCheck tự động:** Chạy `blockcheck.sh` qua Cygwin để tự động dò tìm chiến lược vượt DPI phù hợp với nhà mạng
- **Import Log:** Nhập file log blockcheck cũ để parse chiến lược mà không cần quét lại
- **Domain Profiles:** Lưu chiến lược bypass theo cặp (mạng WiFi + domain), tự động phát hiện mạng hiện tại
- **Khởi chạy winws.exe:** Chạy bypass ngầm với quyền Admin, hỗ trợ Start/Stop từ giao diện

## Yêu cầu

- Windows 10/11
- .NET 10+ (hoặc tương đương)
- Zapret binaries (tải riêng bằng script `download_zapret_binaries.ps1`)

## Cài đặt

1. Clone repository:
   ```
   git clone https://github.com/BDTG/Zapret-DPI-Bypass-Wrapper.git
   ```

2. Tải zapret binaries:
   ```powershell
   .\download_zapret_binaries.ps1
   ```

3. Build và chạy:
   ```
   cd ZapretGUI
   dotnet run
   ```

## Hướng dẫn sử dụng

1. **Mở app** → Nhập domain bị chặn vào ô "Domain cần kiểm tra"
2. **Bấm "BlockCheck"** → Chờ cửa sổ CMD quét xong
3. **Chọn chiến lược** từ danh sách → Bấm **"Áp dụng & Lưu"**
4. **Bấm "Khởi chạy (Start)"** → winws.exe chạy ngầm với cấu hình đã chọn
5. Lần sau mở app → Profile được lưu sẵn → Bấm **Load** là dùng luôn

## Cấu trúc dự án

```
DPI/
├── ZapretGUI/                    # WPF Application
│   ├── Views/ZapretControl.xaml   # Giao diện chính
│   ├── Models/                    # ZapretConfig, DomainProfile
│   ├── Services/                  # ZapretRunner, ProfileManager
│   └── zapret-win-bundle/         # (gitignored) Cygwin + blockcheck
├── download_zapret_binaries.ps1   # Script tải binaries
└── .gitignore
```

## License

MIT
