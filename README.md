# ResShortcut – đổi res NVIDIA bằng phím tắt

App nhỏ cho Windows, chạy nền ở khay hệ thống. Bấm **một phím tắt** là chuyển màn hình từ **res bình thường**
(vd `1920 x 1080`) sang **res tùy chọn** mà bạn đã tạo trong **NVIDIA Control Panel → Custom Resolution**
(vd `1440 x 1080` để chơi res kéo giãn). Bấm lần nữa là về lại res bình thường.

- Phím tắt toàn cục, mặc định **`Ctrl + Alt + F8`** (đổi được, dùng 1 phím đơn như `F8` / `Pause` cũng được).
- Đọc danh sách **custom res của NVIDIA** trực tiếp từ driver (NVAPI) và gắn nhãn `[NVIDIA custom]`,
  có tùy chọn chỉ hiện những res đó.
- Có thể gán thêm phím riêng: một phím **chỉ sang res tùy chọn**, một phím **chỉ về res bình thường**.
- Icon ở khay đổi màu: **xanh dương** = đang ở res bình thường, **xanh lá** = đang ở res tùy chọn.
- Nút **"Thử ngay"** có đếm ngược 15 giây – nếu màn hình đen / báo *Out of range*, cứ chờ là tự quay lại.
- Chọn chế độ scaling: giữ nguyên theo NVIDIA Control Panel / kéo giãn / căn giữa.
- Tự về res bình thường khi thoát app, khởi động cùng Windows, có tham số dòng lệnh.
- Không cần quyền Admin, không can thiệp vào game: app chỉ gọi API đổi độ phân giải chuẩn của Windows
  (`ChangeDisplaySettingsEx`), giống như bạn đổi res trong Settings.

---

## Bước 1 – Tạo res tùy chọn trong NVIDIA Control Panel

App **không tự tạo** res mới. Res tùy chọn phải có sẵn trong NVIDIA Control Panel:

1. Chuột phải ra Desktop → **NVIDIA Control Panel**.
2. **Display → Change resolution → Customize...**
3. Tick **Enable resolutions not exposed by the display** → bấm **Create Custom Resolution...**
4. Nhập **Horizontal pixels** / **Vertical lines** (vd `1440` / `1080`) và **Refresh rate** (vd `144`) →
   **Test** → **Yes** để lưu.
5. *(Nếu muốn hình bị kéo giãn – stretched)* vào **Display → Adjust desktop size and position**:
   - Scaling mode: **Full-screen**
   - Perform scaling on: **GPU**
   - Tick **Override the scaling mode set by games and programs** → **Apply**.

> Mẹo: trong app có nút **"Mở NVIDIA Control Panel"** và nút **"Làm mới"** để cập nhật danh sách sau khi tạo res.

## Bước 2 – Lấy file `ResShortcut.exe`

**Cách 1 – tải bản build sẵn:** vào tab **Actions** của repo → chọn lần build mới nhất → tải artifact
**ResShortcut** (hoặc vào **Releases** nếu đã có bản phát hành).

**Cách 2 – tự build (không cần cài gì thêm):**

1. Tải mã nguồn về (Code → Download ZIP) và giải nén.
2. Double-click **`build.bat`**.
3. File chạy nằm ở **`bin\ResShortcut.exe`**.

`build.bat` dùng trình biên dịch C# có sẵn trong Windows (.NET Framework 4.x – mặc định có trên Windows 10/11),
không cần Visual Studio.

> Windows SmartScreen có thể cảnh báo vì file exe chưa được ký số: bấm **More info → Run anyway**.

## Bước 3 – Sử dụng

1. Chạy `ResShortcut.exe`. Lần đầu sẽ mở cửa sổ **Cài đặt**:

   | Mục | Ý nghĩa |
   |---|---|
   | **Màn hình** | Chọn màn hình cần đổi res (mặc định màn hình chính). Dòng chữ xám bên dưới cho biết đọc được bao nhiêu custom res từ NVIDIA. |
   | **Res bình thường** | Res bạn hay dùng. Bấm **"Lấy res hiện tại"** để chọn nhanh. |
   | **Res tùy chọn** | Res muốn chuyển sang – custom res NVIDIA được xếp lên đầu và có nhãn `[NVIDIA custom]`. Bấm **"Thử ngay"** để thử. |
   | **Scaling** | *Giữ nguyên* = theo NVIDIA Control Panel (khuyên dùng). *Kéo giãn* / *Căn giữa* = app yêu cầu Windows scale khi chuyển res. |
   | **Phím tắt** | Bấm vào ô rồi nhấn tổ hợp phím. `Backspace` / `Delete` / `Esc` để xóa. |
   | **Tùy chọn** | Khởi động cùng Windows · Tự về res bình thường khi thoát · Lưu res vào Windows (giữ sau khi khởi động lại) · Hiện thông báo. |

2. Bấm **Lưu**. App nằm ở khay hệ thống (góc phải thanh Taskbar, có thể nằm trong mũi tên `^`).
3. Bấm phím tắt để chuyển qua lại. Chuột phải icon để: xem res hiện tại, chuyển res, mở Cài đặt, Thoát.
   Double-click icon để mở Cài đặt.

### Tham số dòng lệnh

Dùng cấu hình đã lưu, chạy xong thoát ngay (tiện để tạo shortcut, gắn vào Stream Deck, Steam launch...):

```
ResShortcut.exe --toggle    chuyển qua lại
ResShortcut.exe --custom    sang res tùy chọn
ResShortcut.exe --normal    về res bình thường
ResShortcut.exe --startup   chạy nền, không hiện thông báo chào
```

### File cấu hình

`ResShortcut.ini` nằm cạnh file exe (nếu thư mục đó ghi được), nếu không thì ở `%APPDATA%\ResShortcut\`.
Ví dụ:

```ini
Display=\\.\DISPLAY1
NormalRes=1920x1080@144
CustomRes=1440x1080@144
Scaling=Keep
HotkeyToggle=3,119      ; Ctrl(2)+Alt(1) + F8 (mã phím 119)
```

## Xử lý sự cố

| Vấn đề | Cách xử lý |
|---|---|
| **"Không đăng ký được phím tắt"** | Phím đang bị app khác chiếm (Discord, OBS, NVIDIA overlay `Alt+F9`/`Alt+Z`...). Chọn tổ hợp khác. |
| **Không thấy res custom trong danh sách** | Tạo res trong NVIDIA Control Panel rồi bấm **Làm mới**. Nếu dòng trạng thái báo không đọc được từ NVIDIA, bỏ tick *Chỉ hiện res custom* – mọi res Windows nhận (kể cả custom) vẫn hiện trong danh sách. |
| **Báo lỗi khi chuyển res** | Res/Hz đó chưa được Windows chấp nhận. Kiểm tra lại custom res trong NVIDIA Control Panel (bấm **Test** ở đó). |
| **Màn hình đen / Out of range** | Khi bấm "Thử ngay": chờ 15 giây sẽ tự quay lại. Khi dùng phím tắt: bấm lại phím để về res bình thường. |
| **Res tùy chọn có viền đen, không kéo giãn** | Làm bước 1.5 (Scaling mode = Full-screen, scaling trên GPU), hoặc chọn Scaling = *Kéo giãn* trong app. |
| **Đổi res khi đang trong game bị văng ra Desktop** | Game chạy *Exclusive Fullscreen* sẽ bị ảnh hưởng khi đổi res. Nên đổi res **trước** khi vào game, hoặc để game ở chế độ *Borderless / Windowed Fullscreen*. |
| **Laptop: không có Custom Resolution** | Màn hình laptop thường nối qua card onboard (Intel/AMD), NVIDIA Control Panel không cho tạo custom res cho màn đó. Dùng màn hình rời cắm vào cổng của card NVIDIA. |
| **Gỡ app** | Chuột phải icon → Thoát, bỏ tick *Khởi động cùng Windows* trước đó (hoặc xóa trong Task Manager → Startup), rồi xóa file exe và `ResShortcut.ini`. |

## Mã nguồn

| File | Nội dung |
|---|---|
| `src/DisplayManager.cs` | Liệt kê màn hình / mode, đổi res bằng `ChangeDisplaySettingsEx` (kiểm tra bằng `CDS_TEST` trước khi đổi). |
| `src/NvApi.cs` | Đọc custom res của NVIDIA qua `NvAPI_DISP_EnumCustomDisplay` (chỉ đọc). |
| `src/ResSwitcher.cs` | Logic chuyển qua lại (dựa vào res hiện tại, không cần nhớ trạng thái). |
| `src/TrayApp.cs` | Icon khay, menu, đăng ký phím tắt toàn cục (`RegisterHotKey`). |
| `src/SettingsForm.cs` | Cửa sổ Cài đặt. |
| `src/HotkeyBox.cs`, `src/Hotkey.cs` | Ô nhập phím tắt và định dạng phím. |
| `src/AppConfig.cs` | Đọc/ghi `ResShortcut.ini`, khởi động cùng Windows. |
| `build.bat` | Build bằng `csc.exe` có sẵn của Windows. |
| `.github/workflows/build.yml` | Build tự động trên GitHub Actions (Windows), đẩy tag `v*` để tạo Release. |
