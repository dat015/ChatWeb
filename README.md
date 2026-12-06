# ChatWeb

Web chat realtime: **React 19 + TypeScript (Vite)** · **ASP.NET Core .NET 10 + SignalR** · **PostgreSQL**.

Tính năng: đăng ký, đăng nhập (JWT + refresh token), tìm người dùng, chat 1-1 realtime, trạng thái online, "đang nhập...", số tin chưa đọc, thu hồi tin nhắn, tải lịch sử theo trang, tự kết nối lại khi mất mạng.

- Kiến trúc, design pattern, cách xử lý các vấn đề hệ thống: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- Thiết kế database và backup: [docs/DATABASE.md](docs/DATABASE.md)

## Cấu trúc thư mục

```
ChatWeb/
├── backend/
│   ├── src/
│   │   ├── ChatWeb.Domain/          # Entity + quy tắc nghiệp vụ (không phụ thuộc gì)
│   │   ├── ChatWeb.Application/     # Use-case, DTO, validator, interface
│   │   ├── ChatWeb.Infrastructure/  # EF Core/PostgreSQL, JWT, hash mật khẩu, migrations
│   │   └── ChatWeb.Api/             # Endpoints, SignalR hub, Program.cs
│   └── tests/ChatWeb.UnitTests/
├── frontend/
│   └── src/
│       ├── features/auth/           # Đăng nhập / đăng ký / phiên
│       ├── features/chat/           # Chat: API, SignalR client, reducer, components
│       └── shared/                  # httpClient, sessionStore, UI dùng chung
├── database/                        # schema.sql (sinh từ migration), backup.ps1, restore.ps1
└── docs/
```

## Chạy trên máy

Yêu cầu: .NET SDK 10, Node.js 22+, PostgreSQL (máy này đang có bản 19).

**1. Cấu hình bí mật cho backend** (chỉ làm một lần, máy này đã làm sẵn):

```powershell
cd backend/src/ChatWeb.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=chatweb;Username=chatweb_app;Password=<mật khẩu>"
dotnet user-secrets set "Jwt:SigningKey" "<chuỗi ngẫu nhiên dài ít nhất 32 ký tự>"
```

**2. Chạy backend** tại http://localhost:5080. Ở môi trường dev, app tự chạy migration khi khởi động:

```powershell
dotnet run --project backend/src/ChatWeb.Api
```

**3. Chạy frontend** tại http://localhost:5173. Vite proxy `/api` và `/hubs` sang backend:

```powershell
cd frontend; npm install; npm run dev
```

Mở 2 trình duyệt khác nhau (hoặc một cửa sổ thường và một cửa sổ ẩn danh), đăng ký 2 tài khoản rồi nhắn tin cho nhau.

## Lệnh hữu ích

| Việc | Lệnh (chạy trong `backend/`) |
|---|---|
| Chạy unit test | `dotnet test` |
| Tạo migration mới | `dotnet ef migrations add <Ten> --project src/ChatWeb.Infrastructure --startup-project src/ChatWeb.Api --output-dir Persistence/Migrations` |
| Sinh lại `database/schema.sql` | `dotnet ef migrations script --idempotent --project src/ChatWeb.Infrastructure --startup-project src/ChatWeb.Api --output ..\database\schema.sql` |
| Kiểm tra kiểu frontend | `npm run typecheck` (trong `frontend/`) |
| Build frontend | `npm run build` (trong `frontend/`) |
