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

## 3. Các chức năng

### 3.1 Luồng khách bấm số

Khi khách bấm vào một dịch vụ, hệ thống kiểm tra theo thứ tự:

1. Kiểm tra lịch hoạt động của dịch vụ.
2. Ngoài giờ: vô hiệu hóa nút và hiện popup ngoài giờ.
3. Trong giờ: kiểm tra trạng thái quầy.
4. Không có quầy đang hoạt động: vô hiệu hóa và hiển thị lý do theo trạng thái quầy.
5. Ngược lại: cho phép lấy số.

### 3.2 Quy tắc cấp số (TicketNumberingRule)

- Hai loại quy tắc: **chung** (gắn vào Unit) và **riêng** (gắn vào Service). Dịch vụ không có quy tắc riêng dùng quy tắc chung của đơn vị và dùng chung một bộ đếm.
- Định dạng **3 ký tự mã + 5 chữ số** (ví dụ `HCM00007` hoặc `00007LLT`); mã lấy từ mã dịch vụ hoặc nhập tay; đặt ở đầu hoặc cuối; có số bắt đầu.
- Chỉ reset theo ngày. Chốt số bằng bảng bộ đếm `TicketSequence`.
- Có chức năng xem thử: gửi mã dịch vụ, nhận về số mẫu.
- Hàm cấp số: `GenerateNumberAsync(serviceCode)` trong `TicketNumberingRuleSvc`.

### 3.3 Phân số vào quầy

Thứ tự ưu tiên khi chọn quầy:

1. Quầy có ít khách đang chờ hơn.
2. Bằng nhau: quầy đang rảnh.
3. Tất cả đang bận: quầy đã phục vụ ít lượt hơn trong ngày.
4. Vẫn bằng: quầy mới mở, chưa xử lý khách nào.
5. Vẫn bằng: luân phiên, quầy lâu chưa được phân số nhất sẽ đến lượt.

Với dịch vụ `AtIssue`, phân quầy ngay khi cấp số (có xử lý quầy đang ngưng nhận số); với `AtCall`, phân lúc gọi số.

### 3.4 Ticket (phiếu / STT)

- Danh sách có lọc: STT, người xử lý, thời gian cấp, thời gian sử dụng, dịch vụ, quầy, lý do hủy; xuất xlsx theo bộ lọc.
- Cấp số thủ công.
- Gọi số (có gọi lại, gọi số tiếp theo không cần truyền id), hoàn thành, bỏ qua (chuyển sang vắng), đặt số ưu tiên.
- **Chuyển quầy**: quầy gửi yêu cầu, phiếu chuyển sang `Transferred`; quầy nhận tiếp nhận hoặc từ chối; sau 120 giây không phản hồi thì tự nhận; xung đột xử lý theo thời gian thực, thao tác nào xảy ra trước được áp dụng.

### 3.5 Phiên làm việc tại quầy (CounterSession)

- Hiện danh sách quầy được phân công cho tài khoản; phân biệt quầy chưa ai truy cập, quầy đã có người mở, quầy có người truy cập nhưng đã đóng.
- Mở phiên làm việc: người vào sau thay người vào trước.
- Ngưng / bật nhận số cho quầy (tự bật lại khi sang ngày mới; số đã nhận vẫn xử lý bình thường).
- Đóng / mở quầy: còn phiếu cần xử lý thì yêu cầu hủy hoặc chuyển quầy.

### 3.6 Thiết bị (Device)

- CRUD thiết bị; gán theo loại: CenterScreen nhiều quầy, CounterScreen một quầy, Kiosk và FeedbackDevice nhiều dịch vụ.
- Danh sách lọc theo từ khóa (tên, IP, dịch vụ, quầy), trạng thái, trạng thái kết nối.
- Chỉnh âm lượng đồng loạt nhiều thiết bị; đổi trạng thái thì đăng xuất thiết bị (hiện giả lập, chờ SignalR).

### 3.7 Mẫu đánh giá và đánh giá

- Mẫu đánh giá: tối đa 5 câu; loại Trắc nghiệm, Câu trả lời nhập, Đánh giá sao; thêm, nhân bản, xóa, sắp xếp, đặt bắt buộc. Chọn mẫu ở Thiết lập hiển thị.
- Đánh giá lưu theo bản chụp (snapshot) mẫu và câu hỏi; đánh giá lại cùng một lượt phục vụ thì ghi đè.
- Thiết bị đánh giá hoạt động **theo quầy** hoặc **theo STT**.
- Danh sách đánh giá có phân trang, lọc theo quầy, xuất xlsx theo bộ lọc.

### 3.8 Tin tức

- Danh sách (STT, tiêu đề, người đăng, thời gian, hành động) chỉ của đơn vị hiện tại.
- Thêm, sửa (lưu thời gian và người cập nhật cuối), xóa, xóa nhiều (có xác nhận).
- Trên App chỉ hiển thị bài đã xuất bản và còn hiệu lực, mới nhất trước.

### 3.9 Thông báo

- Tạo thông báo qua nhiều bước: nội dung (tiêu đề, chương trình tùy chọn, hình thức Email hoặc Notification System, gửi ngay hoặc hẹn giờ, nội dung có lọc không an toàn, đính kèm) rồi chọn người nhận từ khách hàng theo phạm vi đơn vị.
- Không thêm trùng người nhận; lưu trạng thái gửi theo từng người nhận; hỗ trợ thử lại có kiểm soát.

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