# QMS System – Hệ thống quản lý bấm số dịch vụ

Hệ thống cấp số thứ tự và điều phối hàng đợi cho **Trung tâm hành chính dịch vụ công**. Khách đến trung tâm (hoặc đặt lịch trước) sẽ lấy số theo dịch vụ, hệ thống tự phân số vào quầy, nhân viên quầy gọi số và xử lý, khách đánh giá sau khi được phục vụ. Quản trị viên cấu hình đơn vị, dịch vụ, quầy, thiết bị, quy tắc cấp số, tin tức, thông báo và xem báo cáo.

---

## 1. Công nghệ và kỹ thuật chung

| Hạng mục | Nội dung |
|---|---|
| Backend | ASP.NET Core Web API (C#), namespace `QMS_System` |
| ORM / CSDL | Entity Framework Core, PostgreSQL |
| Mapper | Có dùng mapper (chiều đọc: ProjectTo/Map) |
| Mật khẩu | Có hash password |
| Thời gian | Luôn dùng `DateTimeOffset`; quy ước giờ Việt Nam (UTC+7) qua `TimeHelper` |
| Thời gian thực | SignalR (dự kiến, chưa làm; hiện chỉ cập nhật DB) |
| Kiểm thử API | Postman collection |

### Xử lý lỗi và định dạng trả về

- Mọi API trả `ApiResponse<T>` gồm `Status`, `Message`, `Data` (`Ok(...)` / `Error(...)`).
- Các exception đã cấu hình, kế thừa `AppException` và được `GlobalExceptionHandler` bắt tập trung:

| Exception | HTTP |
|---|---|
| `BadRequestException` | 400 |
| `UnauthorizedException` | 401 |
| `ForbiddenException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |

  Lỗi không xác định trả 500 với thông điệp chung, không lộ message gốc. Nếu cần exception mới thì làm theo cùng cấu trúc.

---

## 2. Mô hình dữ liệu

| Model | Mô tả chính |
|---|---|
| **Unit** | Đơn vị / trung tâm, PK là `Code` (mặc định `tt-hcm`); email, số điện thoại duy nhất |
| **Role** | Vai trò, `ListPermission` là mảng quyền (`varchar(10)[]`) |
| **Account** | Tài khoản quản trị / nhân viên; `UserName`, `Email`, `Phone` duy nhất; `AccountStatus` (Inactive, Active, Locked); ảnh đại diện `byte[]`; gắn `UnitCode`, `RoleId`; được phân quầy (nhiều-nhiều) |
| **Service** | Dịch vụ, PK `Code`; `AverageProcessingSeconds`; `CounterAssignmentMode` (`AtIssue`=0 phân quầy khi cấp số, `AtCall`=1 phân quầy khi gọi); `Status` (Inactive, Active) |
| **Counter** | Quầy, PK `Code`; `Status` (Inactive, Active); `OperatingStatus` (Offline=0, Processing=1, Closed=2, Paused=3) |
| **CounterSession** | Phiên làm việc của một tài khoản tại một quầy; mỗi quầy và mỗi tài khoản tối đa 1 phiên đang mở (`EndedAt IS NULL`) |
| **Device** | Thiết bị, PK `Code`; `DeviceType` (CenterScreen=0, CounterScreen=1, Kiosk=2, FeedbackDevice=3); `DeviceStatus` (Inactive, Active); âm lượng, `ShowQueue`, `LastHeartbeatAt` |
| **Ticket** | Phiếu / số thứ tự; `TicketStatus` (Waiting=0, InProgress=1, Completed=2, Skipped=3, Cancelled=4, Transferred=5); `IsPriority`; có thể gắn `BookingId` |
| **TicketHandling** | Một lượt xử lý phiếu tại quầy; `HandlingStatus` (Assigned, Called, Serving, Completed, Transferred, Skipped); `CallCount`; mỗi phiếu tối đa 1 lượt xử lý đang mở; `TransferredFromHandlingId` cho chuyển quầy |
| **TicketNumberingRule / TicketSequence** | Quy tắc cấp số và bộ đếm theo ngày |
| **TicketFeedback** | Đánh giá của khách, mỗi lượt xử lý tối đa 1 đánh giá |
| **Customer** | Khách hàng; CCCD, email duy nhất |
| **Booking** | Lịch hẹn theo khung giờ, có `QrCode` duy nhất; mỗi lịch hẹn tối đa 1 phiếu |
| **News** | Tin tức của đơn vị; `NewsStatus` (Draft, Published); tệp đính kèm tách bảng riêng |
| **Notification** | Thông báo gửi khách; kênh `InApp`, `Email`; trạng thái Pending, Sent, Failed, Read |

Quan hệ nhiều-nhiều: `DeviceCounter`, `DeviceService`, `CounterService`, `AccountCounter`.

---

# QMS System – Hệ thống quản lý bấm số dịch vụ

Hệ thống cấp số thứ tự và điều phối hàng đợi cho **Trung tâm hành chính dịch vụ công**. Khách đến trung tâm (hoặc đặt lịch trước) sẽ lấy số theo dịch vụ, hệ thống tự phân số vào quầy, nhân viên quầy gọi số và xử lý, khách đánh giá sau khi được phục vụ. Quản trị viên cấu hình đơn vị, dịch vụ, quầy, thiết bị, quy tắc cấp số, tin tức, thông báo và xem báo cáo.

---

## 1. Công nghệ và kỹ thuật chung

| Hạng mục | Nội dung |
|---|---|
| Backend | ASP.NET Core Web API (C#), namespace `QMS_System` |
| ORM / CSDL | Entity Framework Core, PostgreSQL |
| Mapper | Có dùng mapper (chiều đọc: ProjectTo/Map) |
| Mật khẩu | Có hash password |
| Thời gian | Luôn dùng `DateTimeOffset`; quy ước giờ Việt Nam (UTC+7) qua `TimeHelper` |
| Thời gian thực | SignalR (dự kiến, chưa làm; hiện chỉ cập nhật DB) |
| Kiểm thử API | Postman collection |

### Xử lý lỗi và định dạng trả về

- Mọi API trả `ApiResponse<T>` gồm `Status`, `Message`, `Data` (`Ok(...)` / `Error(...)`).
- Các exception đã cấu hình, kế thừa `AppException` và được `GlobalExceptionHandler` bắt tập trung:

| Exception | HTTP |
|---|---|
| `BadRequestException` | 400 |
| `UnauthorizedException` | 401 |
| `ForbiddenException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |

  Lỗi không xác định trả 500 với thông điệp chung, không lộ message gốc. Nếu cần exception mới thì làm theo cùng cấu trúc.

---

## 2. Mô hình dữ liệu

| Model | Mô tả chính |
|---|---|
| **Unit** | Đơn vị / trung tâm, PK là `Code` (mặc định `tt-hcm`); email, số điện thoại duy nhất |
| **Role** | Vai trò, `ListPermission` là mảng quyền (`varchar(10)[]`) |
| **Account** | Tài khoản quản trị / nhân viên; `UserName`, `Email`, `Phone` duy nhất; `AccountStatus` (Inactive, Active, Locked); ảnh đại diện `byte[]`; gắn `UnitCode`, `RoleId`; được phân quầy (nhiều-nhiều) |
| **Service** | Dịch vụ, PK `Code`; `AverageProcessingSeconds`; `CounterAssignmentMode` (`AtIssue`=0 phân quầy khi cấp số, `AtCall`=1 phân quầy khi gọi); `Status` (Inactive, Active) |
| **Counter** | Quầy, PK `Code`; `Status` (Inactive, Active); `OperatingStatus` (Offline=0, Processing=1, Closed=2, Paused=3) |
| **CounterSession** | Phiên làm việc của một tài khoản tại một quầy; mỗi quầy và mỗi tài khoản tối đa 1 phiên đang mở (`EndedAt IS NULL`) |
| **Device** | Thiết bị, PK `Code`; `DeviceType` (CenterScreen=0, CounterScreen=1, Kiosk=2, FeedbackDevice=3); `DeviceStatus` (Inactive, Active); âm lượng, `ShowQueue`, `LastHeartbeatAt` |
| **Ticket** | Phiếu / số thứ tự; `TicketStatus` (Waiting=0, InProgress=1, Completed=2, Skipped=3, Cancelled=4, Transferred=5); `IsPriority`; có thể gắn `BookingId` |
| **TicketHandling** | Một lượt xử lý phiếu tại quầy; `HandlingStatus` (Assigned, Called, Serving, Completed, Transferred, Skipped); `CallCount`; mỗi phiếu tối đa 1 lượt xử lý đang mở; `TransferredFromHandlingId` cho chuyển quầy |
| **TicketNumberingRule / TicketSequence** | Quy tắc cấp số và bộ đếm theo ngày |
| **TicketFeedback** | Đánh giá của khách, mỗi lượt xử lý tối đa 1 đánh giá |
| **Customer** | Khách hàng; CCCD, email duy nhất |
| **Booking** | Lịch hẹn theo khung giờ, có `QrCode` duy nhất; mỗi lịch hẹn tối đa 1 phiếu |
| **News** | Tin tức của đơn vị; `NewsStatus` (Draft, Published); tệp đính kèm tách bảng riêng |
| **Notification** | Thông báo gửi khách; kênh `InApp`, `Email`; trạng thái Pending, Sent, Failed, Read |

Quan hệ nhiều-nhiều: `DeviceCounter`, `DeviceService`, `CounterService`, `AccountCounter`.

---

## 3. Các chức năng chính

- **Lấy số**: khách chọn dịch vụ trên kiosk hoặc đặt lịch hẹn trước để nhận số thứ tự.
- **Cấp số và phân quầy**: hệ thống tự cấp số theo cài đặt của đơn vị và điều phối số vào quầy phù hợp.
- **Quản lý phiếu (STT)**: xem danh sách, lọc, xuất báo cáo, cấp số thủ công, gọi số, hoàn thành, bỏ qua, ưu tiên, chuyển quầy.
- **Phiên làm việc tại quầy**: nhân viên mở phiên, đóng / mở quầy, ngưng nhận số.
- **Quản lý thiết bị**: màn hình trung tâm, màn hình quầy, kiosk, thiết bị đánh giá.
- **Mẫu đánh giá và đánh giá**: tạo mẫu khảo sát, thu thập và thống kê đánh giá của khách.
- **Tin tức**: đăng và quản lý tin của đơn vị, hiển thị trên ứng dụng.
- **Thông báo**: gửi thông báo đến khách hàng qua email hoặc hệ thống thông báo.

---

## 4. Dữ liệu khởi tạo

- **DbSeeder**: tạo đơn vị mặc định `tt-hcm`, role `Admin` và tài khoản admin.

---

## 5. Postman

- Collection đã có mục login, không tạo thêm.
- Mỗi thư mục trong collection là bộ test case cho một API.
- Chỉ dùng 2 biến: `baseUrl` và `accessToken` (thiết lập khi đăng nhập thành công; `accessToken` có thể là biến môi trường).
- Dùng biến `:code` khi cần tìm theo mã của đối tượng.

---

## 6. Hạng mục chưa hoàn thiện

- SignalR (đăng nhập thiết bị, đăng xuất thiết bị, cập nhật hàng đợi thời gian thực).
- Kết nối phần cứng thật cho thiết bị.