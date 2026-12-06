# ChatWeb – Thiết kế Database & Backup

PostgreSQL 19 · EF Core 10 (Npgsql) · quy ước tên `snake_case`

> **Nguồn sự thật duy nhất là code**: cấu trúc bảng được định nghĩa trong
> `backend/src/ChatWeb.Infrastructure/Persistence/Configurations/*.cs` và sinh ra bằng EF Core Migrations.
> File [`database/schema.sql`](../database/schema.sql) được **sinh tự động** từ migration (không sửa tay):
>
> ```powershell
> dotnet ef migrations script --idempotent --project src/ChatWeb.Infrastructure --startup-project src/ChatWeb.Api --output ..\database\schema.sql
> ```

## 1. Sơ đồ quan hệ (ERD)

```mermaid
erDiagram
    users ||--o{ refresh_tokens : "có"
    users ||--o{ conversation_members : "tham gia"
    conversations ||--o{ conversation_members : "gồm"
    conversations ||--o{ messages : "chứa"
    users ||--o{ messages : "gửi"

    users {
        uuid id PK "UUID v7 (tăng dần theo thời gian)"
        citext username UK
        citext email UK
        text password_hash "PBKDF2-SHA512"
        varchar display_name
        text avatar_url
        bool is_active
        timestamptz last_seen_at
        timestamptz created_at
        timestamptz updated_at
    }
    refresh_tokens {
        uuid id PK
        uuid user_id FK
        text token_hash UK "SHA-256, không lưu token gốc"
        timestamptz expires_at
        inet created_by_ip
        varchar user_agent
        timestamptz revoked_at
        uuid replaced_by_id FK "token rotation"
    }
    conversations {
        uuid id PK
        smallint type "1=direct 2=group"
        varchar name "chỉ dùng cho group"
        varchar direct_key UK "idNhỏ:idLớn"
        uuid created_by FK
        timestamptz created_at
        timestamptz last_message_at
    }
    conversation_members {
        uuid conversation_id PK,FK
        uuid user_id PK,FK
        smallint role "0 member 1 admin 2 owner"
        timestamptz joined_at
        bigint last_read_message_id FK
    }
    messages {
        bigint id PK "identity, tăng dần"
        uuid conversation_id FK
        uuid sender_id FK "null = tin hệ thống"
        smallint type "1 text 9 system"
        text content "<= 4000 ký tự"
        timestamptz created_at
        timestamptz deleted_at "xóa mềm (thu hồi)"
    }
```

## 2. Giải thích các quyết định

| Quyết định | Lý do |
|---|---|
| Chat 1-1 và chat nhóm dùng chung bảng `conversations` | Một luồng code gửi/nhận cho cả hai loại. Sau này thêm chat nhóm không phải đổi schema. |
| `direct_key = "<idNhỏ>:<idLớn>"` có UNIQUE | Hai người chỉ có đúng một cuộc chat 1-1. Nếu cả hai bấm "nhắn tin" cùng lúc, DB chặn bản ghi thứ hai (xem [ARCHITECTURE.md](ARCHITECTURE.md) mục 4). |
| `users.id` dùng UUID v7 | Id được sinh ở .NET nên không cần hỏi DB. UUID v7 tăng dần theo thời gian, nên chèn vào B-tree không bị phân mảnh như UUID v4. |
| `messages.id` dùng `bigint identity` | Tăng dần nên phân trang keyset được: `WHERE id < @before ORDER BY id DESC LIMIT 30`. Index nhỏ hơn UUID. |
| Index `(conversation_id, id DESC)` | Phục vụ truy vấn nặng nhất hệ thống là tải lịch sử chat. Có index này, PostgreSQL đọc đúng 30 dòng cần lấy. |
| `last_read_message_id` nằm trong bảng members | Số tin chưa đọc là số tin có `id >` giá trị này, không cần bảng "đã đọc" riêng cho từng tin. |
| Xóa mềm bằng `deleted_at` | Khi thu hồi, API không trả nội dung về client nữa, nhưng dữ liệu vẫn còn để khôi phục hoặc kiểm tra. |
| `citext` cho username và email | Coi `Dat` và `dat` là trùng. UNIQUE index cũng không phân biệt hoa thường. |
| CHECK constraint (`ck_*`) | Chốt chặn cuối ngay trong DB: dữ liệu sai không vào được dù có ai ghi thẳng vào DB, không qua API. |
| Khóa ngoại có `ON DELETE` rõ ràng | Xóa user thì refresh token của user đó bị xóa theo (CASCADE). Tin nhắn vẫn giữ lại, chỉ `sender_id` được đặt về NULL (SET NULL). |
| Trạng thái online **không** lưu vào DB | Thay đổi liên tục, nên giữ trong RAM. Chỉ ghi `last_seen_at` khi user ngắt kết nối hoàn toàn. |
| Không có `edited_at`, `reply_to_id` | Phiên bản đầu chưa có tính năng sửa tin hay trả lời tin (YAGNI). Khi cần thì thêm bằng migration mới. |

## 3. Tạo database (đã làm sẵn trên máy này)

Chạy bằng tài khoản `postgres`:

```sql
CREATE ROLE chatweb_app LOGIN PASSWORD '<mật khẩu riêng của app>';
CREATE DATABASE chatweb OWNER chatweb_app;
\c chatweb
CREATE EXTENSION IF NOT EXISTS citext;
```

Backend chỉ kết nối bằng `chatweb_app`, không dùng `postgres` (nguyên tắc quyền tối thiểu).
Bảng được tạo tự động khi chạy backend ở môi trường Development (`MigrateDatabaseAsync`).
Trên production, sinh file SQL bằng `dotnet ef migrations script` rồi chạy có kiểm soát.

## 4. Chiến lược backup

### 4.1 Các tầng bảo vệ

| Tầng | Cách làm | Khôi phục được khi |
|---|---|---|
| 1. Xóa mềm | `messages.deleted_at` | Người dùng lỡ tay thu hồi tin |
| 2. Backup logic hằng ngày | `pg_dump -Fc` lúc 2h sáng; giữ 7 bản theo ngày + 4 bản Chủ nhật | DB bị mất hoặc hỏng. Quay về bản tối đa 24h trước |
| 3. Bản sao ngoài máy | Copy `D:\backups\chatweb` sang ổ khác, OneDrive hoặc NAS | Hỏng ổ cứng, mất máy |
| 4. (Production) PITR | Bật WAL archiving + base backup (pgBackRest / Barman) | Cần quay về một thời điểm bất kỳ, chỉ mất vài phút dữ liệu |

### 4.2 Script

- [`database/backup.ps1`](../database/backup.ps1): dump có nén, xoay vòng bản cũ, ghi log vào `backup.log`, tự xóa file nếu dump lỗi. Tự tìm `pg_dump` trong `C:\Program Files\PostgreSQL\<bản mới nhất>\bin`.
- [`database/restore.ps1`](../database/restore.ps1): mặc định khôi phục vào DB thử `chatweb_restore_test`. Muốn ghi đè DB thật phải thêm `-Force`. Chạy xong tự đếm số dòng để đối chiếu.

Hai script đã được chạy thử trên máy này: backup thành công, restore ra đúng số user và tin nhắn như DB gốc.

Script backup đăng nhập bằng `chatweb_app`. Mật khẩu để trong file `%APPDATA%\postgresql\pgpass.conf`, không ghi vào script. Mật khẩu của `chatweb_app` xem bằng lệnh `dotnet user-secrets list` (chạy trong `backend/src/ChatWeb.Api`):

```
localhost:5432:chatweb:chatweb_app:<mat_khau_chatweb_app>
```

### 4.3 Đặt lịch chạy tự động mỗi ngày (PowerShell quyền Administrator)

```powershell
$action  = New-ScheduledTaskAction -Execute "powershell.exe" -Argument '-NoProfile -ExecutionPolicy Bypass -File "D:\sources\ChatWeb\database\backup.ps1"'
$trigger = New-ScheduledTaskTrigger -Daily -At 2am
Register-ScheduledTask -TaskName "ChatWeb DB Backup" -Action $action -Trigger $trigger
```

### 4.4 Kiểm tra bản backup định kỳ

Một bản backup chưa từng được khôi phục thử thì không thể chắc là dùng được. Mỗi tháng nên chạy:

```powershell
$env:PGPASSWORD = '<mật khẩu postgres>'
.\restore.ps1 -File <bản .dump mới nhất>
```

Sau đó so số dòng `users / conversations / messages` in ra với DB thật.
