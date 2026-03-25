# Cách chạy project

## 1) Cài phần mềm bắt buộc

- **Windows**
- **.NET SDK 10.0** (vì project target `net10.0` và `net10.0-windows`)
- **MySQL Server 8.x** (project dùng `Pomelo.EntityFrameworkCore.MySql`)
- **IDE**: Visual Studio 2022 (có workload .NET desktop + ASP.NET) hoặc VS Code + C# extension

## 2) Lấy source code

- Copy/clone toàn bộ thư mục dự án `SportClub`
- Mở terminal tại thư mục gốc dự án

## 3) Tạo database MySQL

- Tạo DB tên `sportclub` trong MySQL (chỉ cần tạo tên database thôi, không cần build schema đâu)
- Hiện tại connection string trong code đang là:
  - server: `localhost`
  - port: `3306`
  - user: `root`
  - password: `135790`
  - database: `sportclub`

Bạn cần chỉnh đồng bộ 2 chỗ nếu máy mới dùng user/password khác:

- `SportClub.Backend/appsettings.json` (`ConnectionStrings:DefaultConnection`)
- `SportClub.UI/Database/DatabaseConfig.cs` (`ConnectionString`)

## 4) Restore & build

Chạy lần lượt:

```powershell
dotnet restore .\SportClub.Backend\SportClub.Backend.csproj
dotnet restore .\SportClub.UI\SportClub.UI.csproj

dotnet build .\SportClub.Backend\SportClub.Backend.csproj
dotnet build .\SportClub.UI\SportClub.UI.csproj
```

## 5) Chạy Backend trước

```powershell
dotnet run --project .\SportClub.Backend\SportClub.Backend.csproj
```

- Backend chạy ở: `http://localhost:5099`
- UI đang gọi cứng API tại `http://localhost:5099/`, nên backend phải chạy đúng cổng này.

## 6) Chạy UI (WPF)

Mở terminal mới:

```powershell
dotnet run --project .\SportClub.UI\SportClub.UI.csproj
```

UI startup sẽ gọi `Database.Migrate()` và backend cũng có đoạn tự đảm bảo schema, nên DB sẽ được chuẩn hóa tự động khi chạy.

## 7) Đăng nhập mặc định (nếu DB mới)

Trong seed có sẵn tài khoản:
- `admin`
- `reception`

(Nếu không login được, thường là DB cũ/seed chưa chạy do lỗi kết nối.)

---

## Lỗi thường gặp

- **`Couldn't connect to MySQL`**: sai user/password/port trong 2 file config.
- **`NETSDK`/`TargetFramework net10.0 not supported`**: chưa cài .NET 10 SDK.
- **UI mở nhưng không tải dữ liệu**: backend chưa chạy hoặc chạy sai port.
- **Firewall/antivirus chặn localhost**: cho phép app truy cập local network.

