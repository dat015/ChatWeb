# ChatWeb – Kiến trúc, Design Pattern và cách xử lý các vấn đề hệ thống

## 1. Tổng quan

```mermaid
flowchart LR
    subgraph Browser["Trình duyệt (React)"]
        UI[Components] --> Provider[ChatProvider<br/>reducer + side-effects]
        Provider --> Http[httpClient<br/>REST]
        Provider --> HubClient[ChatHubClient<br/>SignalR]
        Http --> Session[sessionStore<br/>access token trong RAM]
        HubClient --> Session
    end

    subgraph Api["ChatWeb.Api (.NET 10)"]
        Endpoints[Minimal API endpoints]
        Hub[ChatHub]
        Notifier[SignalRChatNotifier]
    end

    subgraph App["ChatWeb.Application"]
        Services[AuthService · ConversationService<br/>MessageService · PresenceService]
        Ports[(Interfaces:<br/>Repositories · IChatQueries<br/>IChatNotifier · ITokenService ...)]
    end

    subgraph Infra["ChatWeb.Infrastructure"]
        Ef[AppDbContext · Repositories · ChatQueries]
        Sec[JwtTokenService · PasswordHasher]
        Presence[InMemoryPresenceTracker]
    end

    Http -- "/api/*" --> Endpoints
    HubClient -- "WebSocket /hubs/chat" --> Hub
    Endpoints --> Services
    Hub --> Services
    Services --> Ports
    Ef -. implements .-> Ports
    Sec -. implements .-> Ports
    Presence -. implements .-> Ports
    Notifier -. implements .-> Ports
    Notifier --> Hub
    Ef --> DB[(PostgreSQL)]
```

**Hướng phụ thuộc chỉ đi vào trong:** `Api → Infrastructure → Application → Domain`.
Domain không phụ thuộc vào project nào. Application chỉ biết interface, không biết EF Core, PostgreSQL hay SignalR.

| Project | Chứa gì | Phụ thuộc |
|---|---|---|
| `ChatWeb.Domain` | Entity, quy tắc nghiệp vụ, `Result`/`Error` | Không gì cả |
| `ChatWeb.Application` | Use-case (service), DTO, validator, **interface** (port) | Domain, FluentValidation |
| `ChatWeb.Infrastructure` | EF Core, PostgreSQL, JWT, hash mật khẩu, presence | Application |
| `ChatWeb.Api` | HTTP endpoint, SignalR hub, cấu hình, composition root | Application, Infrastructure |
| `ChatWeb.UnitTests` | Test Domain và Application (không cần DB) | Domain, Application |

## 2. Các design pattern đã dùng và lý do

### Backend

| Pattern | Ở đâu | Tại sao |
|---|---|---|
| **Clean Architecture** (Ports & Adapters) | Cách chia 4 project | Logic nghiệp vụ không dính vào framework. Muốn đổi PostgreSQL sang SQL Server hay SignalR sang thứ khác thì chỉ viết lại adapter, use-case giữ nguyên. Test use-case cũng không cần DB (xem `AuthServiceTests`). |
| **Rich Domain Model + Factory Method** | `User.Register`, `Conversation.CreateDirect`, `Message.CreateText` | Entity có `private set` nên chỉ tạo hoặc sửa được qua method có kiểm tra. Ví dụ: không thể tạo chat 1-1 với chính mình, `last_message_at` không bao giờ bị lùi. Quy tắc nằm đúng một chỗ, không rải khắp controller. |
| **Aggregate** (DDD) | `Conversation` quản lý `Members`. `Message` là aggregate riêng | Thành viên luôn thay đổi cùng cuộc trò chuyện. Tin nhắn có thể tới hàng triệu nên không gộp vào `Conversation`: không ai load cả lịch sử chỉ để thêm một tin. |
| **Repository** | `IUserRepository`, `IConversationRepository`... | Application diễn đạt nhu cầu bằng ngôn ngữ nghiệp vụ (`FindIdByDirectKeyAsync`), không phải bằng LINQ hay SQL. Mỗi method viết riêng cho một nhu cầu (không dùng generic repository chung chung). |
| **Unit of Work** | `IUnitOfWork` (do `AppDbContext` hiện thực) | Một use-case lưu đúng một lần, trong một transaction. Ví dụ gửi tin: thêm `message` và cập nhật `last_message_at` cùng thành công hoặc cùng thất bại. |
| **CQRS-lite** | Ghi qua Repository + entity. Đọc qua `IChatQueries` | Màn hình danh sách chat cần join 3 bảng, lấy tin cuối và đếm tin chưa đọc. Nếu load entity rồi map thì rất chậm. Phía đọc nên `Select` thẳng ra DTO với `AsNoTracking`. |
| **Result pattern** | `Result<T>`, `Error`, `AuthErrors`... | Lỗi dự đoán được (sai mật khẩu, không tìm thấy) được trả về như một giá trị, không phải exception. Code dễ đọc hơn, nhanh hơn, và compiler buộc caller xử lý lỗi. Exception chỉ dành cho sự cố thật (mất DB, bug). |
| **Adapter** | `IdentityPasswordHasher`, `SignalRChatNotifier`, `JwtTokenService` | Bọc thư viện bên ngoài vào interface của ta. Tự viết thuật toán hash mật khẩu là sai lầm kinh điển, nên ở đây dùng PBKDF2 của ASP.NET Core Identity. |
| **Observer / Pub-Sub** | `IChatNotifier` → SignalR → client | Use-case chỉ cần nói "có tin mới", không cần biết ai đang nghe và bằng cách nào. |
| **Options pattern** | `JwtOptions` + `ValidateOnStart` | Cấu hình có kiểu dữ liệu. Thiếu hoặc sai key thì app **không khởi động**, thay vì chạy rồi mới lỗi lúc người dùng đăng nhập. |
| **Dependency Injection + Composition Root** | `Program.cs`, `AddApplication/AddInfrastructure/AddApi` | Các tầng chỉ được nối với nhau ở một nơi duy nhất. |
| **Chain of Responsibility** (middleware / filter) | `GlobalExceptionHandler`, `HubExceptionFilter`, `HubRateLimitFilter`, rate limiter HTTP | Những việc chung (bắt lỗi, chống spam, xác thực) bọc quanh mọi request, nên endpoint và hub không phải lặp lại. |
| **Strongly-typed Hub** | `Hub<IChatClient>` | Gõ sai tên sự kiện gửi xuống client thì lỗi ngay lúc biên dịch, không chờ chạy mới phát hiện. |

### Frontend

| Pattern | Ở đâu | Tại sao |
|---|---|---|
| **Feature-based folders** | `features/auth`, `features/chat`, `shared/` | Code của một tính năng nằm chung một chỗ, dễ tìm, dễ xóa. |
| **Container / Presentational** | `ChatProvider` giữ state và side-effect. Các component chỉ hiển thị | Component đơn giản, dễ đọc. Logic phức tạp (SignalR, timer, API) gom về một chỗ. |
| **Reducer (Flux)** | `chatReducer.ts` | Mọi thay đổi state là một action có tên, xử lý bằng hàm thuần (pure). Dễ debug, dễ test, không có side-effect lẫn vào. |
| **Facade** | `httpClient`, `ChatHubClient` | Phần còn lại của app không cần biết chi tiết fetch hay SignalR: không phải tự gắn token, tự refresh, tự kết nối lại. |
| **Singleton + Observer** | `sessionStore` | Có đúng một nguồn sự thật cho phiên đăng nhập. Ai cần thì đăng ký (subscribe) để được báo khi phiên thay đổi. |
| **Custom hooks** | `useAuthForm`, `useDebouncedValue` | Tách logic dùng lại được ra khỏi giao diện. |

## 3. Luồng chính

**Đăng nhập.** `POST /api/auth/login` trả về access token JWT sống 15 phút trong body, và refresh token sống 7 ngày trong cookie `HttpOnly; SameSite=Strict; Path=/api/auth`.
Access token chỉ giữ trong RAM. Khi người dùng F5, frontend gọi `/api/auth/refresh` (trình duyệt tự gửi cookie) để lấy token mới.

**Gửi tin nhắn.**
1. Client gọi `hub.invoke("SendMessage", {conversationId, content})`.
2. Server chạy `MessageService.SendAsync`: validate, kiểm tra người gửi có phải thành viên, tạo `Message`, cập nhật `last_message_at`, rồi lưu trong một transaction.
3. `IChatNotifier.MessageCreatedAsync` gửi tới `Clients.Users(<mọi thành viên>)`. SignalR tự gửi tới mọi tab và thiết bị của từng user.
4. Hub trả tin đã lưu (có Id thật) về làm ack. Frontend bỏ trùng theo Id.

## 4. Các vấn đề hệ thống và cách xử lý

| # | Vấn đề | Xử lý | Code |
|---|---|---|---|
| 1 | **Race condition khi đăng ký**: 2 người cùng đăng ký một username, cả hai đều qua bước "kiểm tra đã tồn tại". | UNIQUE index trong DB là chốt chặn cuối. `AppDbContext` dịch lỗi PostgreSQL `23505` thành `UniqueConstraintViolationException`, sau đó trả 409. | `AppDbContext.SaveChangesAsync`, `AuthService.RegisterAsync` |
| 2 | **Hai người cùng bấm "nhắn tin" cho nhau** dẫn tới 2 cuộc chat 1-1 trùng nhau. | `direct_key` UNIQUE. Người chậm hơn gặp xung đột thì lấy luôn cuộc chat người kia vừa tạo, nên thao tác này idempotent. | `ConversationService.CreateDirectAsync` |
| 3 | **Bị lộ mật khẩu** khi rò rỉ DB. | Hash bằng PBKDF2-SHA512, có salt, 100k vòng lặp. Tự hash lại khi thuật toán được nâng cấp (`SuccessRehashNeeded`). | `IdentityPasswordHasher`, `AuthService.LoginAsync` |
| 4 | **Dò tài khoản**: kẻ gian thử xem username nào tồn tại. | Sai username hay sai mật khẩu đều trả cùng một thông báo. | `AuthErrors.InvalidCredentials` |
| 5 | **Brute-force mật khẩu, spam đăng ký** | Rate limit theo IP: tối đa 10 request/phút cho login và register. | `RateLimitPolicies` |
| 6 | **XSS lấy trộm token** | Access token chỉ nằm trong RAM. Refresh token để trong cookie HttpOnly nên JavaScript không đọc được. React tự escape nội dung tin nhắn (không dùng `dangerouslySetInnerHTML`). | `sessionStore.ts`, `AuthEndpoints` |
| 7 | **CSRF** (trang lạ lợi dụng cookie của người dùng) | Cookie `SameSite=Strict` và chỉ gửi kèm đường dẫn `/api/auth`. Các API khác dùng header Bearer nên không bị ảnh hưởng. | `AuthEndpoints.CreateCookieOptions` |
| 8 | **Refresh token bị đánh cắp** | Token rotation: mỗi lần refresh thì thu hồi token cũ. Nếu token đã thu hồi lâu mà vẫn bị dùng lại, coi là bị trộm và **thu hồi toàn bộ phiên** của user. Token chỉ được lưu dưới dạng hash SHA-256. | `AuthService.RefreshAsync` |
| 9 | **Nhiều request cùng gặp token hết hạn** dẫn tới gọi `/refresh` nhiều lần, các lần đó thu hồi lẫn nhau. | Frontend gộp các lần gọi (single-flight) và xếp hàng giữa các tab bằng Web Locks. Backend cho 30 giây "ân hạn", không coi việc này là bị trộm. | `sessionStore.refresh`, `RefreshToken.WasRotatedWithin` |
| 10 | **WebSocket không gửi được header Authorization** | Token đi qua query string `access_token`, server chỉ chấp nhận cách này cho đường dẫn `/hubs/*`. `accessTokenFactory` lấy token còn hạn mỗi lần (re)connect. | `ApiServiceCollectionExtensions.AddJwtAuthentication`, `ChatHubClient` |
| 11 | **Một người mở nhiều tab hoặc nhiều thiết bị** | Gửi bằng `Clients.Users(userId)`, SignalR tự gom mọi connection. Presence đếm số connection: chỉ báo offline khi **tab cuối cùng** đóng. | `ChatHub`, `InMemoryPresenceTracker` |
| 12 | **Tin nhắn tới 2 lần** (ack và broadcast) | Reducer gộp theo `message.id`, chỉ tăng số chưa đọc khi `id` mới hơn tin cuối. | `chatReducer.receiveMessage` |
| 13 | **Thứ tự tin nhắn** | `messages.id` là bigint tăng dần do DB cấp. Client luôn sắp xếp theo id, không theo giờ máy client. | `MessageConfiguration`, `mergeMessages` |
| 14 | **Mất mạng hoặc server khởi động lại** | Kết nối lại theo 2 tầng: `withAutomaticReconnect`, sau đó exponential backoff. Kết nối lại xong thì tải lại danh sách chat và **gộp** trang tin mới nhất, nên không mất tin bị lỡ. Ô nhập bị khóa và có banner báo trạng thái. | `ChatHubClient`, `ChatProvider.onResynced` |
| 15 | **Gửi realtime thất bại sau khi đã lưu DB** | Notifier chỉ ghi log, không làm hỏng request. Client tự đồng bộ khi kết nối lại (mục 14). | `SignalRChatNotifier.SendAsync` |
| 16 | **Spam tin nhắn qua WebSocket** (rate limit HTTP không áp dụng được) | Hub filter giới hạn mỗi user 30 lời gọi trong 10 giây. Frontend chỉ gửi "đang gõ" tối đa 1 lần mỗi 3 giây. Giới hạn kích thước message SignalR là 32 KB. | `HubRateLimitFilter`, `ChatProvider.notifyTyping` |
| 17 | **Xem trộm cuộc trò chuyện của người khác** | Mọi use-case đều kiểm tra quyền thành viên. Người ngoài nhận **404** chứ không phải 403, để không tiết lộ cuộc trò chuyện đó có tồn tại. | `ConversationErrors.NotFound` |
| 18 | **Lịch sử chat dài thì phân trang chậm** | Dùng keyset pagination (`WHERE id < @before`) kết hợp index `(conversation_id, id DESC)`. Tốc độ như nhau ở trang 1 hay trang 1000, và không bị lệch trang khi có tin mới chen vào (OFFSET thì bị). | `ChatQueries.GetMessagesAsync` |
| 19 | **Lỗi lộ thông tin nội bộ** (stack trace, SQL) | `GlobalExceptionHandler` và `HubExceptionFilter` ghi log đầy đủ ở server, client chỉ nhận ProblemDetails (RFC 9457) với thông báo chung. | `Common/GlobalExceptionHandler.cs` |
| 20 | **Kết quả tìm kiếm cũ đè kết quả mới** | Debounce 300ms và hủy request cũ bằng `AbortController`. Ký tự `%` và `_` do người dùng gõ được escape trong câu LIKE. | `UserSearch.tsx`, `ChatQueries.EscapeLikePattern` |
| 21 | **Gõ tiếng Việt bằng bộ gõ (IME), Enter bị hiểu nhầm là gửi** | Bỏ qua phím Enter khi `isComposing`. | `MessageComposer.handleKeyDown` |
| 22 | **Bí mật bị commit lên git** | Connection string và JWT key nằm trong **user-secrets**, `appsettings.json` không chứa bí mật nào. App kiểm tra cấu hình ngay khi khởi động. | `JwtOptions`, `DependencyInjection.AddInfrastructure` |
| 23 | **DB tạm thời không kết nối được** | `EnableRetryOnFailure` của Npgsql tự thử lại khi gặp lỗi mạng hoặc lỗi tạm thời. | `AddInfrastructure` |

## 5. Giới hạn hiện tại và hướng mở rộng

- **Chạy nhiều server**: hiện presence (`InMemoryPresenceTracker`) và SignalR chỉ đúng khi chạy một instance. Muốn scale thì thêm Redis backplane (`AddStackExchangeRedis`) và viết `RedisPresenceTracker`. Nhờ interface `IPresenceTracker`, phía Application không phải sửa gì.
- **Chat nhóm**: DB và Domain đã hỗ trợ sẵn (`ConversationType.Group`, `MemberRole`), chỉ còn thiếu use-case tạo nhóm và giao diện.
- **Gửi ảnh/file**: thêm `MessageType.Image`, upload lên object storage, tin nhắn chỉ lưu URL.
- **Đăng xuất đồng bộ giữa các tab**: dùng `BroadcastChannel` để báo các tab khác xóa token trong RAM ngay lập tức.
- **Idempotency khi gửi lại tin**: thêm `client_message_id` (UNIQUE theo người gửi) để mạng chập chờn có gửi lại cũng không bị trùng tin.
