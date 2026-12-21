-- =====================================================================
-- SEED DỮ LIỆU LỚN CHO qms_system (PostgreSQL) - PHIÊN BẢN LÀM LẠI
-- Đơn vị dùng để seed: TT-HN (tiền tố HN) và TT-HCM (tiền tố HCM)
-- Chạy 1 lần duy nhất. Toàn bộ nằm trong 1 transaction: lỗi thì rollback hết.
-- Muốn chạy lại thì chạy reset_seed_data.sql trước.
--
-- Mật khẩu của mọi tài khoản/khách hàng seed = mật khẩu của tài khoản Admin đầu tiên
-- (copy PasswordHash từ admin nên không cần biết thuật toán hash).
--
-- SO VỚI BẢN CŨ:
--   - News: bỏ cột Attachments, tệp đính kèm nằm ở bảng NewsAttachments;
--     thêm ExpiredAt, UpdatedAt, UpdatedByAccountId; NewsStatus chỉ còn Draft/Published.
--   - Notification tách 2 tầng: Notifications (nội dung) + NotificationRecipients (từng người nhận).
--   - Account không còn CounterCode: gán quầy qua bảng nối AccountCounter (nhiều-nhiều).
--   - Ticket có IsPriority; phiếu chờ của dịch vụ phân quầy khi cấp số (AtIssue) có TicketHandling Assigned.
--   - Role "Nhân viên" được tạo kèm danh sách quyền làm việc tại quầy.
--   - Trạng thái quầy: quầy có phiên mở thì Đang xử lý / Ngưng nhận số / Đóng quầy,
--     quầy không có phiên mở là Không làm việc.
--   - Bỏ phần đánh giá (TicketFeedbacks) vì đã đổi sang đánh giá theo mẫu; xem mục 9b cuối script.
--
-- ENUM ĐÃ ĐỐI CHIẾU VỚI MODEL:
--   Ticket:         Waiting=0, InProgress=1, Completed=2, Skipped=3, Cancelled=4, Transferred=5
--   TicketHandling: Assigned=0, Called=1, Serving=2, Completed=3, Transferred=4, Skipped=5
--   TicketNumberingRule: Scope System=0 / Service=1; CodeSource ServiceCode=0 / Manual=1;
--                        CodePosition Prefix=0 / Suffix=1
--   Counter: Status Inactive=0/Active=1; OperatingStatus Offline=0, Processing=1, Closed=2, Paused=3
--   Service: CounterAssignmentMode AtIssue=0 / AtCall=1; Status Inactive=0/Active=1
--   Device:  Type CenterScreen=0, CounterScreen=1, Kiosk=2, FeedbackDevice=3; Status Inactive=0/Active=1
--   News:    Draft=0, Published=1
--   Notification: Channel InApp=0 / Email=1; SendMode Immediate=0 / Scheduled=1
--   NotificationRecipient: Pending=0, Success=1, Failed=2
-- ENUM CHƯA ĐỐI CHIẾU (vẫn là giả định, kiểm tra lại trước khi chạy):
--   Customer.Status, Booking.Status
-- TÊN BẢNG NỐI GIẢ ĐỊNH THEO QUY ƯỚC EF: AccountCounter("AccountsId","CountersCode")
-- =====================================================================

BEGIN;

-- ---------------------------------------------------------------------
-- 0. THAM SỐ
-- ---------------------------------------------------------------------
CREATE TEMP TABLE _cfg (k text PRIMARY KEY, v bigint NOT NULL);

INSERT INTO _cfg(k, v) VALUES
  -- Số lượng dữ liệu (mỗi đơn vị)
  ('n_services_per_unit', 20),            -- tối đa 20 (có 20 tên dịch vụ mẫu)
  ('n_counters_per_unit', 15),
  ('n_devices_per_unit', 8),
  ('n_staff_per_unit', 30),               -- 2 nhân viên / quầy; phải <= 2 * n_counters_per_unit
                                          -- nv01..nv15 làm ca sáng, nv16..nv30 làm ca chiều
  ('n_admins_per_unit', 2),
  ('n_news_per_unit', 40),
  ('n_notifications_per_unit', 100),
  -- Số lượng dữ liệu (toàn hệ thống)
  ('n_customers', 5000),
  ('n_bookings', 4000),
  -- Lịch sử làm việc
  ('history_days', 45),                   -- số ngày quá khứ có phiên làm việc
  ('tickets_per_session_min', 8),
  ('tickets_per_session_max', 14),
  ('open_sessions_per_unit', 8),          -- số quầy đang mở phiên hôm nay mỗi đơn vị
                                          -- trong đó nv07 -> ngưng nhận số, nv08 -> đóng quầy
  ('priority_percent', 10),               -- % phiếu là số ưu tiên
  -- Enum Counter / Service / Device / News (đã đối chiếu)
  ('counter_active', 1),
  ('op_offline', 0), ('op_processing', 1), ('op_closed', 2), ('op_paused', 3),
  ('device_active', 1), ('device_inactive', 0),
  ('news_draft', 0), ('news_published', 1),
  -- Enum Customer / Booking (GIẢ ĐỊNH - sửa theo code của bạn)
  ('customer_active', 1), ('customer_locked', 0),
  ('booking_booked', 0), ('booking_checked_in', 1), ('booking_cancelled', 2), ('booking_expired', 3),
  -- Enum Ticket (đã đối chiếu model)
  ('ticket_waiting', 0), ('ticket_serving', 1), ('ticket_completed', 2), ('ticket_skipped', 3), ('ticket_cancelled', 4),
  -- Enum TicketHandling (đã đối chiếu model)
  ('handling_assigned', 0), ('handling_called', 1), ('handling_serving', 2), ('handling_completed', 3),
  ('handling_transferred', 4), ('handling_skipped', 5),
  -- Enum Notification (đã đối chiếu model)
  ('channel_inapp', 0), ('channel_email', 1),
  ('mode_immediate', 0), ('mode_scheduled', 1),
  ('rec_pending', 0), ('rec_success', 1), ('rec_failed', 2);

CREATE FUNCTION pg_temp.cfg(text) RETURNS bigint LANGUAGE sql STABLE
AS $$ SELECT v FROM _cfg WHERE k = $1 $$;

-- Hàm tiện ích
CREATE FUNCTION pg_temp.pick(arr text[]) RETURNS text LANGUAGE sql VOLATILE
AS $$ SELECT arr[1 + floor(random() * array_length(arr, 1))::int] $$;

CREATE FUNCTION pg_temp.rand_name() RETURNS text LANGUAGE sql VOLATILE AS $$
  SELECT pg_temp.pick(ARRAY['Nguyễn','Trần','Lê','Phạm','Hoàng','Huỳnh','Phan','Vũ','Võ','Đặng','Bùi','Đỗ','Hồ','Ngô','Dương','Lý'])
   || ' ' || pg_temp.pick(ARRAY['Minh','Anh','Ngọc','Thanh','Hoài','Gia','Bảo','Quốc','Hữu','Thị','Văn'])
   || ' ' || pg_temp.pick(ARRAY['An','Bình','Châu','Dũng','Giang','Hà','Hải','Hạnh','Hiếu','Hoa','Hùng','Huy','Khoa','Lan','Linh','Long','Mai','Nam','Nga','Phong','Phương','Quân','Sơn','Thảo','Trang','Tuấn','Vy','Yến'])
$$;

-- Ghép ngày + giờ theo giờ Việt Nam thành timestamptz
CREATE FUNCTION pg_temp.local_ts(d date, t time) RETURNS timestamptz LANGUAGE sql IMMUTABLE
AS $$ SELECT (d + t) AT TIME ZONE 'Asia/Ho_Chi_Minh' $$;

-- Chặn chạy trùng và kiểm tra điều kiện đầu vào
DO $$
BEGIN
  IF EXISTS (SELECT 1 FROM "Services" WHERE "Code" LIKE 'HN-DV%' OR "Code" LIKE 'HCM-DV%') THEN
    RAISE EXCEPTION 'Dữ liệu seed đã tồn tại. Chạy reset_seed_data.sql trước khi chạy lại.';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM "Accounts" a JOIN "Roles" r ON r."Id" = a."RoleId" WHERE r."Name" = 'Admin') THEN
    RAISE EXCEPTION 'Không tìm thấy tài khoản nào thuộc role Admin để lấy PasswordHash.';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM "Units" WHERE lower("Code") IN ('tt-hn', 'tt-hcm')) THEN
    RAISE EXCEPTION 'Không có đơn vị tt-hn / tt-hcm (không phân biệt hoa thường).';
  END IF;
  IF pg_temp.cfg('n_staff_per_unit') > 2 * pg_temp.cfg('n_counters_per_unit') THEN
    RAISE EXCEPTION 'n_staff_per_unit phải <= 2 * n_counters_per_unit.';
  END IF;
END $$;

-- Role Nhân viên: chỉ tạo khi chưa có (không ghi đè quyền nếu bạn đã chỉnh).
-- Quyền: xem phiếu (8.1), xử lý phiếu (8.4), đặt số ưu tiên (8.5),
--        chuyển quầy (16.1-16.3), phiên làm việc tại quầy (17.1-17.3)
INSERT INTO "Roles"("Name","Description","ListPermission")
SELECT 'Nhân viên', 'Nhân viên quầy',
       ARRAY['8.1','8.4','8.5','16.1','16.2','16.3','17.1','17.2','17.3']::varchar(10)[]
WHERE NOT EXISTS (SELECT 1 FROM "Roles" WHERE "Name" = 'Nhân viên');

-- Lấy hash mật khẩu của tài khoản đầu tiên thuộc role Admin (không phụ thuộc username)
CREATE TEMP TABLE _pw AS
SELECT a."PasswordHash" AS h
FROM "Accounts" a JOIN "Roles" r ON r."Id" = a."RoleId"
WHERE r."Name" = 'Admin'
ORDER BY a."Id" LIMIT 1;

-- Dùng đúng mã đơn vị đang có trong DB (tt-hn / tt-hcm, hoa hay thường đều được)
-- sys_code: mã 3 ký tự của quy tắc cấp số chung của đơn vị
CREATE TEMP TABLE _units (idx int, code text, prefix text, sys_code text);
INSERT INTO _units
SELECT (row_number() OVER (ORDER BY "Code"))::int,
       "Code",
       CASE WHEN lower("Code") = 'tt-hn' THEN 'HN' ELSE 'HCM' END,
       CASE WHEN lower("Code") = 'tt-hn' THEN 'HNI' ELSE 'HCM' END
FROM "Units" WHERE lower("Code") IN ('tt-hn', 'tt-hcm');

-- ---------------------------------------------------------------------
-- 1. DỊCH VỤ
-- ---------------------------------------------------------------------
CREATE TEMP TABLE _service_names (n int, name text);
INSERT INTO _service_names VALUES
 (1,'Cấp căn cước công dân'),(2,'Đăng ký khai sinh'),(3,'Đăng ký kết hôn'),(4,'Đăng ký khai tử'),
 (5,'Cấp phiếu lý lịch tư pháp'),(6,'Chứng thực bản sao'),(7,'Đăng ký tạm trú'),(8,'Đăng ký thường trú'),
 (9,'Cấp giấy phép xây dựng'),(10,'Đăng ký kinh doanh hộ cá thể'),(11,'Đăng ký thành lập doanh nghiệp'),
 (12,'Cấp giấy chứng nhận quyền sử dụng đất'),(13,'Đăng ký biến động đất đai'),(14,'Cấp đổi giấy phép lái xe'),
 (15,'Đăng ký xe'),(16,'Tra cứu thông tin bảo hiểm xã hội'),(17,'Cấp thẻ bảo hiểm y tế'),
 (18,'Hỗ trợ kê khai thuế thu nhập cá nhân'),(19,'Xác nhận tình trạng hôn nhân'),(20,'Tiếp nhận phản ánh kiến nghị');

INSERT INTO "Services"("Code","Name","Description","Image","AverageProcessingSeconds","CounterAssignmentMode","Status","UnitCode")
SELECT u.prefix || '-DV' || lpad(s.n::text, 2, '0'),
       s.name,
       'Tiếp nhận và giải quyết thủ tục: ' || lower(s.name),
       NULL,
       120 + (random() * 780)::int,                 -- 2..15 phút
       (random() < 0.3)::int,                       -- 70% AtIssue (0), 30% AtCall (1)
       CASE WHEN s.n % 10 = 0 THEN 0 ELSE 1 END,    -- mỗi đơn vị có vài dịch vụ Inactive
       u.code
FROM _units u
JOIN _service_names s ON s.n <= pg_temp.cfg('n_services_per_unit');

-- Danh sách dịch vụ Active dùng để random
CREATE TEMP TABLE _svc AS
SELECT row_number() OVER (ORDER BY "Code") AS rn, "Code" AS code, "UnitCode" AS unit_code
FROM "Services"
WHERE "UnitCode" IN (SELECT code FROM _units) AND "Status" = 1;

-- ---------------------------------------------------------------------
-- 1b. QUY TẮC CẤP SỐ
--     - Mỗi đơn vị: 1 quy tắc chung (Scope = 0, gắn Unit), mã nhập tay, mã đặt đầu,
--       bắt đầu từ 1. Bỏ qua nếu đơn vị đã có quy tắc chung (ví dụ do DbSeeder tạo).
--     - Một số dịch vụ có quy tắc riêng (Scope = 1, gắn Service), mã nhập tay.
--       Mã riêng khác mã chung của đơn vị để số vé không bị trùng giữa hai dãy.
-- ---------------------------------------------------------------------
INSERT INTO "TicketNumberingRules"("Scope","UnitCode","ServiceCode","CodeSource","ManualCode","CodePosition","StartNumber","CreatedAt")
SELECT 0, u.code, NULL, 1, u.sys_code, 0, 1, now()
FROM _units u
WHERE NOT EXISTS (SELECT 1 FROM "TicketNumberingRules" r WHERE r."UnitCode" = u.code);

-- (số thứ tự dịch vụ, mã 3 ký tự, vị trí mã: 0 đầu / 1 cuối, số bắt đầu)
CREATE TEMP TABLE _svc_rule_codes (n int, code text, pos int, start_no int);
INSERT INTO _svc_rule_codes VALUES
 (1, 'CCD', 0, 1),
 (2, 'KSI', 0, 1),
 (3, 'KHN', 0, 100),
 (5, 'LLT', 1, 1),
 (6, 'CTH', 0, 1),
 (9, 'GPX', 1, 1),
 (11, 'DKD', 0, 1),
 (14, 'GPL', 0, 1);

INSERT INTO "TicketNumberingRules"("Scope","UnitCode","ServiceCode","CodeSource","ManualCode","CodePosition","StartNumber","CreatedAt")
SELECT 1, NULL, sv."Code", 1, rc.code, rc.pos, rc.start_no, now()
FROM "Services" sv
JOIN _units u ON u.code = sv."UnitCode"
JOIN _svc_rule_codes rc ON sv."Code" = u.prefix || '-DV' || lpad(rc.n::text, 2, '0')
WHERE sv."Status" = 1;

-- ---------------------------------------------------------------------
-- 2. QUẦY + liên kết quầy-dịch vụ
--    OperatingStatus mặc định Offline, sẽ cập nhật theo phiên làm việc ở mục 7
-- ---------------------------------------------------------------------
INSERT INTO "Counters"("Code","UnitCode","Name","Description","Status","OperatingStatus")
SELECT u.prefix || '-Q' || lpad(g::text, 2, '0'),
       u.code,
       'Quầy ' || lpad(g::text, 2, '0'),
       'Quầy giao dịch số ' || g || ' - ' || u.code,
       pg_temp.cfg('counter_active')::int,
       pg_temp.cfg('op_offline')::int
FROM _units u CROSS JOIN generate_series(1, pg_temp.cfg('n_counters_per_unit')::int) g;

-- Mỗi quầy phục vụ 5 dịch vụ ngẫu nhiên của đơn vị (chỉ dịch vụ Active)
INSERT INTO "CounterService"("CountersCode","ServicesCode")
SELECT c."Code", x.code
FROM "Counters" c
CROSS JOIN LATERAL (
  SELECT sv.code FROM _svc sv WHERE sv.unit_code = c."UnitCode" ORDER BY random() LIMIT 5
) x
WHERE c."UnitCode" IN (SELECT code FROM _units)
ON CONFLICT DO NOTHING;

-- Đảm bảo mỗi dịch vụ có ít nhất 1 quầy phục vụ
INSERT INTO "CounterService"("CountersCode","ServicesCode")
SELECT c."Code", sv.code
FROM (SELECT code, unit_code, row_number() OVER (PARTITION BY unit_code ORDER BY code) AS k FROM _svc) sv
JOIN (SELECT "Code", "UnitCode", row_number() OVER (PARTITION BY "UnitCode" ORDER BY "Code") AS k,
             count(*) OVER (PARTITION BY "UnitCode") AS total
      FROM "Counters" WHERE "UnitCode" IN (SELECT code FROM _units)) c
  ON c."UnitCode" = sv.unit_code AND c.k = ((sv.k - 1) % c.total) + 1
ON CONFLICT DO NOTHING;

-- ---------------------------------------------------------------------
-- 3. THIẾT BỊ + liên kết
--    Type: 0 CenterScreen, 1 CounterScreen, 2 Kiosk, 3 FeedbackDevice
--    Mỗi đơn vị (8 thiết bị): 2 màn hình trung tâm, 2 màn hình quầy, 2 kiosk, 2 thiết bị đánh giá
--    Heartbeat: g=4,8 offline | g=5 chưa từng kết nối | g=7 inactive | còn lại online
-- ---------------------------------------------------------------------
INSERT INTO "Devices"("Code","UnitCode","Name","Type","Status","IpAddress","Volume","ShowQueue","LastHeartbeatAt","CreatedAt")
SELECT u.prefix || '-DEV' || lpad(g::text, 2, '0'),
       u.code,
       'Thiết bị ' || lpad(g::text, 2, '0') || ' - ' || u.prefix,
       (g - 1) % 4,
       CASE WHEN g % 7 = 0 THEN pg_temp.cfg('device_inactive')::int ELSE pg_temp.cfg('device_active')::int END,
       CASE WHEN g % 5 = 0 THEN NULL ELSE '192.168.' || (10 + u.idx) || '.' || (10 + g) END,
       30 + (g * 10) % 61,
       CASE WHEN (g - 1) % 4 IN (0, 1) THEN (g % 3 <> 0) END,      -- chỉ 2 loại màn hình có ShowQueue
       CASE WHEN g % 7 = 0 THEN now() - interval '1 day'
            WHEN g % 5 = 0 THEN NULL
            WHEN g % 4 = 0 THEN now() - (5 + random() * 25) * interval '1 minute'
            ELSE now() - random() * interval '30 seconds' END,
       now() - (30 + random() * 150) * interval '1 day'
FROM _units u CROSS JOIN generate_series(1, pg_temp.cfg('n_devices_per_unit')::int) g;

-- Màn hình trung tâm (Type = 0): nhiều quầy
INSERT INTO "DeviceCounter"("CountersCode","DevicesCode")
SELECT x."Code", d."Code"
FROM "Devices" d
CROSS JOIN LATERAL (
  SELECT c."Code" FROM "Counters" c WHERE c."UnitCode" = d."UnitCode" ORDER BY random() LIMIT 5
) x
WHERE d."UnitCode" IN (SELECT code FROM _units) AND d."Type" = 0
ON CONFLICT DO NOTHING;

-- Màn hình quầy (Type = 1): đúng 1 quầy, mỗi màn hình một quầy riêng
INSERT INTO "DeviceCounter"("CountersCode","DevicesCode")
SELECT c."Code", d."Code"
FROM (SELECT "Code", "UnitCode",
             row_number() OVER (PARTITION BY "UnitCode" ORDER BY "Code") AS k
      FROM "Devices"
      WHERE "UnitCode" IN (SELECT code FROM _units) AND "Type" = 1) d
JOIN (SELECT "Code", "UnitCode",
             row_number() OVER (PARTITION BY "UnitCode" ORDER BY "Code") AS k,
             count(*) OVER (PARTITION BY "UnitCode") AS total
      FROM "Counters"
      WHERE "UnitCode" IN (SELECT code FROM _units)) c
  ON c."UnitCode" = d."UnitCode" AND c.k = ((d.k - 1) % c.total) + 1
ON CONFLICT DO NOTHING;

-- Kiosk (Type = 2) và thiết bị đánh giá (Type = 3): nhiều dịch vụ
INSERT INTO "DeviceService"("DevicesCode","ServicesCode")
SELECT d."Code", x.code
FROM "Devices" d
CROSS JOIN LATERAL (
  SELECT sv.code FROM _svc sv WHERE sv.unit_code = d."UnitCode" ORDER BY random() LIMIT 8
) x
WHERE d."UnitCode" IN (SELECT code FROM _units) AND d."Type" IN (2, 3)
ON CONFLICT DO NOTHING;

-- ---------------------------------------------------------------------
-- 4. TÀI KHOẢN (quản trị + nhân viên) + phân quầy
--    Username: hn.ql01, hn.nv01 ... | nhân viên nv<N> làm chính ở quầy Q<N>
--    Phân quầy qua bảng nối AccountCounter; nv chia hết cho 5 được phân thêm 1 quầy nữa.
-- ---------------------------------------------------------------------
INSERT INTO "Accounts"("UserName","PasswordHash","Email","Phone","FullName","Avatar","UnitCode","RoleId","Status","CreatedAt","LastLoginAt")
SELECT lower(u.prefix) || '.ql' || lpad(g::text, 2, '0'),
       (SELECT h FROM _pw),
       lower(u.prefix) || '.ql' || lpad(g::text, 2, '0') || '@example.com',
       '09' || lpad((u.idx * 100 + 90 + g)::text, 8, '0'),
       pg_temp.rand_name(),
       NULL,
       u.code,
       (SELECT "Id" FROM "Roles" WHERE "Name" = 'Admin'),
       1,
       now() - (60 + random() * 120) * interval '1 day',
       now() - random() * interval '3 days'
FROM _units u CROSS JOIN generate_series(1, pg_temp.cfg('n_admins_per_unit')::int) g;

INSERT INTO "Accounts"("UserName","PasswordHash","Email","Phone","FullName","Avatar","UnitCode","RoleId","Status","CreatedAt","LastLoginAt")
SELECT lower(u.prefix) || '.nv' || lpad(g::text, 2, '0'),
       (SELECT h FROM _pw),
       lower(u.prefix) || '.nv' || lpad(g::text, 2, '0') || '@example.com',
       '09' || lpad((u.idx * 100 + g)::text, 8, '0'),
       pg_temp.rand_name(),
       NULL,
       u.code,
       (SELECT "Id" FROM "Roles" WHERE "Name" = 'Nhân viên'),
       1,
       now() - (30 + random() * 150) * interval '1 day',
       now() - random() * interval '2 days'
FROM _units u CROSS JOIN generate_series(1, pg_temp.cfg('n_staff_per_unit')::int) g;

-- Nhân viên + quầy chính + ca làm (1 = sáng, 2 = chiều)
CREATE TEMP TABLE _staff AS
SELECT a."Id" AS account_id,
       a."UnitCode" AS unit_code,
       u.prefix AS prefix,
       right(a."UserName", 2)::int AS n,
       u.prefix || '-Q' || lpad((((right(a."UserName", 2)::int - 1) % pg_temp.cfg('n_counters_per_unit')::int) + 1)::text, 2, '0') AS counter_code,
       CASE WHEN right(a."UserName", 2)::int <= pg_temp.cfg('n_counters_per_unit') THEN 1 ELSE 2 END AS shift_no
FROM "Accounts" a
JOIN _units u ON u.code = a."UnitCode"
WHERE a."UserName" LIKE lower(u.prefix) || '.nv%';

-- Quầy chính của mỗi nhân viên + quầy phụ cho nhân viên có số thứ tự chia hết cho 5
INSERT INTO "AccountCounter"("AccountsId","CountersCode")
SELECT account_id, counter_code FROM _staff
UNION
SELECT account_id,
       prefix || '-Q' || lpad(((n % pg_temp.cfg('n_counters_per_unit')::int) + 1)::text, 2, '0')
FROM _staff WHERE n % 5 = 0;

-- ---------------------------------------------------------------------
-- 5. TIN TỨC (+ tệp đính kèm)
--    70% đã xuất bản, 30% nháp. Trong số đã xuất bản: 20% đã hết hiệu lực,
--    30% có ngày hết hiệu lực trong tương lai, 50% không hết hạn.
--    25% bài có người cập nhật cuối. Khoảng 1/3 bài có 1 ảnh đính kèm.
-- ---------------------------------------------------------------------
INSERT INTO _cfg(k, v) SELECT 'news_base', COALESCE(max("Id"), 0) FROM "News";

INSERT INTO "News"("Title","Content","Status","CreatedAt","PublishedAt","ExpiredAt","UpdatedAt","UnitCode","PostedByAccountId","UpdatedByAccountId")
SELECT x.title,
       x.content,
       x.status,
       x.created,
       CASE WHEN x.status = pg_temp.cfg('news_published')::int THEN x.created + interval '1 hour' END,
       CASE WHEN x.status = pg_temp.cfg('news_published')::int AND x.r_exp < 0.20
                 THEN x.created + interval '1 hour' + (1 + random() * 20) * interval '1 day'
            WHEN x.status = pg_temp.cfg('news_published')::int AND x.r_exp < 0.50
                 THEN now() + (5 + random() * 55) * interval '1 day' END,
       CASE WHEN x.r_upd < 0.25 THEN LEAST(now(), x.created + (1 + random() * 72) * interval '1 hour') END,
       x.code,
       (SELECT a."Id" FROM "Accounts" a
         WHERE a."UnitCode" = x.code AND a."UserName" LIKE '%.ql%' AND x.g > 0
         ORDER BY random() LIMIT 1),
       CASE WHEN x.r_upd < 0.25 THEN
         (SELECT a."Id" FROM "Accounts" a
           WHERE a."UnitCode" = x.code AND a."UserName" LIKE '%.ql%' AND x.g > 0
           ORDER BY random() LIMIT 1) END
FROM (
  SELECT y.*,
         -- bài đã hết hiệu lực phải đủ cũ để ngày hết hạn nằm trong quá khứ
         CASE WHEN y.status = pg_temp.cfg('news_published')::int AND y.r_exp < 0.20
              THEN now() - (40 + random() * 50) * interval '1 day'
              ELSE now() - random() * interval '90 days' END AS created
  FROM (
    SELECT u.code, g,
           pg_temp.pick(ARRAY['Thông báo lịch làm việc','Hướng dẫn thủ tục','Thông báo bảo trì hệ thống','Điều chỉnh giờ tiếp nhận hồ sơ','Công khai quy trình giải quyết'])
             || ' số ' || g || '/' || u.prefix AS title,
           'Nội dung thông báo số ' || g || ' của ' || u.code || '. Người dân vui lòng theo dõi để thực hiện thủ tục thuận lợi, đúng quy định.' AS content,
           CASE WHEN r.rs < 0.70 THEN pg_temp.cfg('news_published')::int
                ELSE pg_temp.cfg('news_draft')::int END AS status,
           r.rx AS r_exp,
           r.ru AS r_upd
    FROM _units u
    CROSS JOIN generate_series(1, pg_temp.cfg('n_news_per_unit')::int) g
    CROSS JOIN LATERAL (SELECT random() AS rs, random() AS rx, random() AS ru) r
  ) y
) x;

-- Ảnh đính kèm mẫu: ảnh PNG 1x1
INSERT INTO "NewsAttachments"("NewsId","FileName","ContentType","Size","Data","CreatedAt")
SELECT n."Id",
       'hinh-minh-hoa-' || n."Id" || '.png',
       'image/png',
       length(p.data),
       p.data,
       n."CreatedAt"
FROM "News" n
CROSS JOIN (SELECT decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==', 'base64') AS data) p
WHERE n."Id" > pg_temp.cfg('news_base')
  AND n."UnitCode" IN (SELECT code FROM _units)
  AND n."Id" % 3 = 0;

-- ---------------------------------------------------------------------
-- 6. KHÁCH HÀNG
-- ---------------------------------------------------------------------
INSERT INTO "Customers"("Name","CCCD","Email","Phone","Status","SignUpAt","PasswordHash")
SELECT pg_temp.rand_name(),
       '079' || lpad(i::text, 9, '0'),
       'khachhang' || i || '@example.com',
       '09' || lpad(i::text, 8, '0'),
       CASE WHEN random() < 0.97 THEN pg_temp.cfg('customer_active')::int ELSE pg_temp.cfg('customer_locked')::int END,
       now() - random() * interval '180 days',
       (SELECT h FROM _pw)
FROM generate_series(1, pg_temp.cfg('n_customers')::int) i;

INSERT INTO _cfg(k, v) SELECT 'cust_min', min("Id") FROM "Customers";
INSERT INTO _cfg(k, v) SELECT 'cust_max', max("Id") FROM "Customers";

-- ---------------------------------------------------------------------
-- 7. PHIÊN LÀM VIỆC TẠI QUẦY
--    7a. Lịch sử: mỗi nhân viên làm đúng ca của mình (sáng hoặc chiều) ở quầy chính, đã kết thúc
--    7b. Hôm nay: một số quầy đang mở phiên (EndedAt IS NULL)
--    7c. Đồng bộ Counter.OperatingStatus theo phiên:
--        quầy có phiên mở -> Đang xử lý; nv07 -> Ngưng nhận số; nv08 -> Đóng quầy
--        quầy không có phiên mở -> giữ Không làm việc (Offline)
-- ---------------------------------------------------------------------
INSERT INTO _cfg(k, v) SELECT 'session_base', COALESCE(max("Id"), 0) FROM "CounterSessions";

INSERT INTO "CounterSessions"("StartedAt","EndedAt","AccountId","CounterCode")
SELECT pg_temp.local_ts(d::date, sh.st) + random() * interval '10 minutes',
       pg_temp.local_ts(d::date, sh.en) + random() * interval '10 minutes',
       st.account_id,
       st.counter_code
FROM _staff st
CROSS JOIN generate_series(current_date - pg_temp.cfg('history_days')::int, current_date - 1, interval '1 day') d
JOIN (VALUES (1, time '07:30', time '11:30'), (2, time '13:00', time '17:00')) AS sh(shift_no, st, en)
  ON sh.shift_no = st.shift_no
WHERE extract(isodow FROM d) < 6        -- thứ 2..thứ 6
  AND random() > 0.05;                  -- ~5% ca nghỉ

INSERT INTO "CounterSessions"("StartedAt","EndedAt","AccountId","CounterCode")
SELECT now() - (1 + random() * 3) * interval '1 hour', NULL, st.account_id, st.counter_code
FROM _staff st
WHERE st.shift_no = 1                    -- chỉ 1 nhân viên / quầy đang mở phiên
  AND st.n <= pg_temp.cfg('open_sessions_per_unit');

UPDATE "Counters" c
SET "OperatingStatus" = (CASE s.n % 8
                           WHEN 0 THEN pg_temp.cfg('op_closed')
                           WHEN 7 THEN pg_temp.cfg('op_paused')
                           ELSE pg_temp.cfg('op_processing') END)::int
FROM _staff s
WHERE s.counter_code = c."Code"
  AND s.shift_no = 1
  AND s.n <= pg_temp.cfg('open_sessions_per_unit');

-- ---------------------------------------------------------------------
-- 8. PHIẾU + XỬ LÝ cho các phiên đã kết thúc
-- ---------------------------------------------------------------------
CREATE TEMP TABLE _sess AS
SELECT s."Id" AS session_id, s."CounterCode" AS counter_code,
       s."StartedAt" AS s_start, s."EndedAt" AS s_end,
       (pg_temp.cfg('tickets_per_session_min')
         + floor(random() * (pg_temp.cfg('tickets_per_session_max') - pg_temp.cfg('tickets_per_session_min') + 1)))::int AS cnt
FROM "CounterSessions" s
WHERE s."EndedAt" IS NOT NULL AND s."Id" > pg_temp.cfg('session_base');

CREATE TEMP TABLE _stage AS
SELECT row_number() OVER (ORDER BY ss.session_id, g.k) AS n,
       ss.session_id, ss.counter_code, g.k, ss.cnt, ss.s_start, ss.s_end,
       (SELECT cs."ServicesCode" FROM "CounterService" cs
         WHERE cs."CountersCode" = ss.counter_code ORDER BY random() LIMIT 1) AS service_code
FROM _sess ss
CROSS JOIN LATERAL generate_series(1, ss.cnt) AS g(k);

CREATE TEMP TABLE _tl1 AS
SELECT st.*, sv."AverageProcessingSeconds" AS avg_sec,
       (1 + (random() < 0.2)::int + (random() < 0.05)::int) AS call_count,
       (random() < 0.06) AS no_show
FROM _stage st JOIN "Services" sv ON sv."Code" = st.service_code;

CREATE TEMP TABLE _tl2 AS
SELECT t.*,
       t.called_at + (t.call_count - 1) * interval '90 seconds' AS last_called_at
FROM (
  SELECT x.*,
         x.s_start + (x.k - 1) * ((x.s_end - x.s_start) / x.cnt) + random() * interval '120 seconds' AS called_at
  FROM _tl1 x
) t;

CREATE TEMP TABLE _tl3 AS
SELECT t.*,
       GREATEST(
         LEAST(t.started_at + t.avg_sec * (0.6 + random() * 0.8) * interval '1 second', t.s_end),
         t.started_at + interval '30 seconds') AS ended_at,
       t.called_at - (3 + random() * 40) * interval '1 minute' AS issued_at
FROM (
  SELECT x.*, x.last_called_at + (20 + random() * 40) * interval '1 second' AS started_at
  FROM _tl2 x
) t;

INSERT INTO _cfg(k, v) SELECT 'ticket_base', COALESCE(max("Id"), 0) FROM "Tickets";
INSERT INTO _cfg(k, v) SELECT 'handling_base', COALESCE(max("Id"), 0) FROM "TicketHandling";

-- Khách vắng mặt khi được gọi -> Ticket = Skipped, Handling = Skipped
-- Number tạm là '' và được đánh số theo quy tắc cấp số ở mục 11
INSERT INTO "Tickets"("Id","Number","Status","ReasonCancelled","IsPriority","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT pg_temp.cfg('ticket_base') + n,
       '',
       CASE WHEN no_show THEN pg_temp.cfg('ticket_skipped')::int ELSE pg_temp.cfg('ticket_completed')::int END,
       CASE WHEN no_show THEN 'Khách vắng mặt khi được gọi' END,
       (random() * 100 < pg_temp.cfg('priority_percent')),
       issued_at,
       CASE WHEN no_show THEN last_called_at + interval '1 minute' ELSE ended_at END,
       service_code,
       NULL
FROM _tl3;

INSERT INTO "TicketHandling"("Id","Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_base') + n,
       CASE WHEN no_show THEN pg_temp.cfg('handling_skipped')::int ELSE pg_temp.cfg('handling_completed')::int END,
       CASE WHEN no_show THEN GREATEST(call_count, 2) ELSE call_count END,
       called_at,
       last_called_at,
       CASE WHEN no_show THEN NULL ELSE started_at END,
       CASE WHEN no_show THEN last_called_at + interval '1 minute' ELSE ended_at END,
       pg_temp.cfg('ticket_base') + n,
       counter_code,
       session_id,
       NULL
FROM _tl3;

-- Đồng bộ identity sau khi chèn Id tường minh
SELECT setval(pg_get_serial_sequence('public."Tickets"', 'Id'), (SELECT max("Id") FROM "Tickets"));
SELECT setval(pg_get_serial_sequence('public."TicketHandling"', 'Id'), (SELECT max("Id") FROM "TicketHandling"));

-- ---------------------------------------------------------------------
-- 9. PHIẾU HỦY (không qua quầy), PHIẾU ĐANG CHỜ, PHIẾU ĐANG PHỤC VỤ
-- ---------------------------------------------------------------------
-- 9a. Phiếu bị hủy ~3% tổng số phiếu đã xử lý
INSERT INTO "Tickets"("Number","Status","ReasonCancelled","IsPriority","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT '',
       pg_temp.cfg('ticket_cancelled')::int,
       pg_temp.pick(ARRAY['Khách hàng hủy phiếu','Hồ sơ chưa đủ điều kiện','Khách rời đi trước khi được gọi','Hết giờ làm việc']),
       false,
       x.issued,
       x.issued + (2 + random() * 20) * interval '1 minute',
       (SELECT sv.code FROM _svc sv WHERE sv.rn = x.idx),
       NULL
FROM (
  SELECT pg_temp.local_ts(current_date - (1 + (random() * (pg_temp.cfg('history_days') - 1))::int),
                          time '07:30' + random() * interval '9 hours') AS issued,
         1 + floor(random() * (SELECT count(*) FROM _svc))::int AS idx
  FROM generate_series(1, (SELECT count(*) FROM _stage)::int * 3 / 100)
) x;

-- 9b. Phiếu đang chờ hôm nay (4 phiếu / dịch vụ Active).
--     Dịch vụ phân quầy khi cấp số (AtIssue = 0): tạo luôn TicketHandling trạng thái Assigned
--     ở một quầy phục vụ dịch vụ đó (ưu tiên quầy đang xử lý). Dịch vụ AtCall chưa phân quầy.
WITH ins AS (
  INSERT INTO "Tickets"("Number","Status","ReasonCancelled","IsPriority","IssuedAt","CompletedAt","ServiceCode","BookingId")
  SELECT '', pg_temp.cfg('ticket_waiting')::int, NULL,
         (random() * 100 < pg_temp.cfg('priority_percent')),
         now() - (1 + random() * 90) * interval '1 minute', NULL, sv.code, NULL
  FROM _svc sv CROSS JOIN generate_series(1, 4)
  RETURNING "Id", "ServiceCode"
)
INSERT INTO "TicketHandling"("Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_assigned')::int, 0, NULL, NULL, NULL, NULL,
       ins."Id", pick.counter_code, NULL, NULL
FROM ins
JOIN "Services" sv ON sv."Code" = ins."ServiceCode" AND sv."CounterAssignmentMode" = 0
CROSS JOIN LATERAL (
  SELECT cs."CountersCode" AS counter_code
  FROM "CounterService" cs
  JOIN "Counters" c ON c."Code" = cs."CountersCode"
  WHERE cs."ServicesCode" = ins."ServiceCode"
  ORDER BY (c."OperatingStatus" = pg_temp.cfg('op_processing')::int) DESC, random()
  LIMIT 1
) pick;

-- 9c. Phiếu đang phục vụ ở các quầy đang mở và không đóng quầy
--     (Ticket = InProgress, Handling = Serving). Quầy đóng quầy không có phiếu đang phục vụ.
CREATE TEMP TABLE _open AS
SELECT row_number() OVER (ORDER BY s."Id") AS n, s."Id" AS session_id, s."CounterCode" AS counter_code,
       (SELECT cs."ServicesCode" FROM "CounterService" cs
         WHERE cs."CountersCode" = s."CounterCode" ORDER BY random() LIMIT 1) AS service_code
FROM "CounterSessions" s
JOIN "Counters" c ON c."Code" = s."CounterCode"
WHERE s."EndedAt" IS NULL
  AND s."Id" > pg_temp.cfg('session_base')
  AND c."OperatingStatus" IN (pg_temp.cfg('op_processing')::int, pg_temp.cfg('op_paused')::int);

INSERT INTO _cfg(k, v) SELECT 'ticket_base2', max("Id") FROM "Tickets";
INSERT INTO _cfg(k, v) SELECT 'handling_base2', max("Id") FROM "TicketHandling";

INSERT INTO "Tickets"("Id","Number","Status","ReasonCancelled","IsPriority","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT pg_temp.cfg('ticket_base2') + n, '', pg_temp.cfg('ticket_serving')::int, NULL, false,
       now() - interval '20 minutes', NULL, service_code, NULL
FROM _open;

INSERT INTO "TicketHandling"("Id","Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_base2') + n, pg_temp.cfg('handling_serving')::int, 1,
       now() - interval '8 minutes', now() - interval '8 minutes', now() - interval '6 minutes', NULL,
       pg_temp.cfg('ticket_base2') + n, counter_code, session_id, NULL
FROM _open;

SELECT setval(pg_get_serial_sequence('public."Tickets"', 'Id'), (SELECT max("Id") FROM "Tickets"));
SELECT setval(pg_get_serial_sequence('public."TicketHandling"', 'Id'), (SELECT max("Id") FROM "TicketHandling"));

-- ---------------------------------------------------------------------
-- 9b'. ĐÁNH GIÁ (TicketFeedbacks)
--     Bản cũ seed 4 cột điểm + Comment, nay đã đổi sang đánh giá theo mẫu
--     (FeedbackTemplate, FeedbackSetting, TicketFeedback + FeedbackAnswer snapshot).
--     CHƯA seed phần này vì chưa có cấu trúc bảng mới. Gửi model FeedbackTemplate,
--     FeedbackSetting, TicketFeedback, FeedbackAnswer để bổ sung.
-- ---------------------------------------------------------------------

-- ---------------------------------------------------------------------
-- 10. LỊCH HẸN
-- ---------------------------------------------------------------------
INSERT INTO "Bookings"("SlotStartAt","SlotEndAt","Status","QrCode","CreatedAt","CustomerId","ServiceCode")
SELECT b.slot,
       b.slot + interval '30 minutes',
       CASE WHEN b.slot < now()
            THEN (CASE WHEN b.r < 0.60 THEN pg_temp.cfg('booking_checked_in')::int
                       WHEN b.r < 0.80 THEN pg_temp.cfg('booking_cancelled')::int
                       ELSE pg_temp.cfg('booking_expired')::int END)
            ELSE (CASE WHEN b.r < 0.85 THEN pg_temp.cfg('booking_booked')::int
                       ELSE pg_temp.cfg('booking_cancelled')::int END)
       END,
       'BK-' || lpad(b.i::text, 6, '0') || '-' || upper(substr(md5(b.i::text || clock_timestamp()::text), 1, 8)),
       LEAST(now() - interval '1 minute', b.slot - (1 + b.r2 * 6) * interval '1 day'),
       b.cust,
       (SELECT sv.code FROM _svc sv WHERE sv.rn = b.idx)
FROM (
  SELECT i,
         random() AS r,
         random() AS r2,
         pg_temp.local_ts(current_date + ((random() * 44)::int - 30),
                          time '08:00' + ((random() * 16)::int) * interval '30 minutes') AS slot,
         (pg_temp.cfg('cust_min') + floor(random() * (pg_temp.cfg('cust_max') - pg_temp.cfg('cust_min') + 1)))::int AS cust,
         1 + floor(random() * (SELECT count(*) FROM _svc))::int AS idx
  FROM generate_series(1, pg_temp.cfg('n_bookings')::int) i
) b;

-- Ghép các lịch hẹn "đã đến" với phiếu đã hoàn thành cùng dịch vụ (1 lịch hẹn - tối đa 1 phiếu)
WITH t AS (
  SELECT "Id", "ServiceCode",
         row_number() OVER (PARTITION BY "ServiceCode" ORDER BY random()) AS rn
  FROM "Tickets"
  WHERE "BookingId" IS NULL AND "Status" = pg_temp.cfg('ticket_completed')::int
),
bk AS (
  SELECT "Id", "ServiceCode",
         row_number() OVER (PARTITION BY "ServiceCode" ORDER BY random()) AS rn
  FROM "Bookings"
  WHERE "Status" = pg_temp.cfg('booking_checked_in')::int
)
UPDATE "Tickets" tk SET "BookingId" = bk."Id"
FROM t JOIN bk ON bk."ServiceCode" = t."ServiceCode" AND bk.rn = t.rn
WHERE tk."Id" = t."Id";

-- Căn khung giờ lịch hẹn theo thời điểm phiếu được cấp (làm tròn xuống 30 phút)
UPDATE "Bookings" b
SET "SlotStartAt" = s.slot_start,
    "SlotEndAt"   = s.slot_start + interval '30 minutes',
    "CreatedAt"   = s.slot_start - (1 + random() * 5) * interval '1 day'
FROM (
  SELECT t."BookingId" AS booking_id,
         date_trunc('hour', t."IssuedAt")
           + (floor(extract(minute FROM t."IssuedAt") / 30) * 30) * interval '1 minute' AS slot_start
  FROM "Tickets" t WHERE t."BookingId" IS NOT NULL
) s
WHERE b."Id" = s.booking_id;

-- Lịch hẹn "đã đến" nhưng không có phiếu -> coi như hết hạn
UPDATE "Bookings" b
SET "Status" = pg_temp.cfg('booking_expired')::int
WHERE b."Status" = pg_temp.cfg('booking_checked_in')::int
  AND NOT EXISTS (SELECT 1 FROM "Tickets" t WHERE t."BookingId" = b."Id");

-- ---------------------------------------------------------------------
-- 11. ĐÁNH SỐ PHIẾU THEO QUY TẮC CẤP SỐ
--     Định dạng 3 ký tự mã + 5 chữ số, ví dụ HCM00007 hoặc 00007LLT.
--     Mỗi phiếu dùng quy tắc riêng của dịch vụ, không có thì dùng quy tắc chung
--     của đơn vị. Số thứ tự đếm riêng cho từng (quy tắc, ngày giờ Việt Nam), nên
--     các dịch vụ dùng chung một quy tắc sẽ chung một dãy số trong ngày.
-- ---------------------------------------------------------------------
CREATE TEMP TABLE _tnum AS
SELECT t."Id" AS ticket_id,
       r."Id" AS rule_id,
       r."CodePosition" AS pos,
       r."StartNumber" AS start_no,
       upper(left(CASE WHEN r."CodeSource" = 1 THEN r."ManualCode" ELSE sv."Code" END, 3)) AS code,
       (t."IssuedAt" AT TIME ZONE 'Asia/Ho_Chi_Minh')::date AS issued_day,
       t."IssuedAt" AS issued_at
FROM "Tickets" t
JOIN "Services" sv ON sv."Code" = t."ServiceCode"
JOIN "TicketNumberingRules" r ON r."Id" = COALESCE(
       (SELECT sr."Id" FROM "TicketNumberingRules" sr WHERE sr."ServiceCode" = t."ServiceCode"),
       (SELECT ur."Id" FROM "TicketNumberingRules" ur WHERE ur."UnitCode" = sv."UnitCode"))
WHERE t."Number" = '';

CREATE TEMP TABLE _tnum2 AS
SELECT ticket_id, rule_id, pos, code, issued_day,
       start_no - 1 + (row_number() OVER (PARTITION BY rule_id, issued_day
                                          ORDER BY issued_at, ticket_id))::int AS seq
FROM _tnum;

UPDATE "Tickets" t
SET "Number" = CASE WHEN n.pos = 0
                    THEN n.code || lpad(n.seq::text, 5, '0')
                    ELSE lpad(n.seq::text, 5, '0') || n.code END
FROM _tnum2 n
WHERE t."Id" = n.ticket_id;

-- Ghi sẵn bộ đếm theo ngày: số cuối cùng đã cấp của mỗi (quy tắc, ngày).
-- Date là 00:00 giờ Việt Nam đổi sang UTC, khớp với cách code C# tính "hôm nay",
-- nên số cấp thật sau khi seed sẽ tiếp nối (LastNumber + 1).
INSERT INTO "TicketSequences"("RuleId","Date","LastNumber")
SELECT rule_id, pg_temp.local_ts(issued_day, time '00:00'), max(seq)
FROM _tnum2
GROUP BY rule_id, issued_day;

-- ---------------------------------------------------------------------
-- 12. THÔNG BÁO + NGƯỜI NHẬN
--     Khách hàng thuộc phạm vi đơn vị = khách đã có lịch hẹn ở dịch vụ của đơn vị.
--     85% thông báo đã gửi (quá khứ): người nhận Thành công (88%) hoặc Thất bại (12%).
--     15% thông báo hẹn giờ (tương lai, chỉ kênh Notification System): người nhận Chờ gửi.
--     Người nhận của thông báo quá khứ không để Chờ gửi, để job gửi nền
--     không tự gửi lại dữ liệu seed.
-- ---------------------------------------------------------------------
INSERT INTO _cfg(k, v) SELECT 'notif_base', COALESCE(max("Id"), 0) FROM "Notifications";

CREATE TEMP TABLE _unit_customers AS
SELECT DISTINCT sv."UnitCode" AS unit_code, b."CustomerId" AS customer_id
FROM "Bookings" b
JOIN "Services" sv ON sv."Code" = b."ServiceCode"
WHERE sv."UnitCode" IN (SELECT code FROM _units);

INSERT INTO "Notifications"("Title","Program","Body","Channel","SendMode","SendAt","TimeZoneId","CreatedAt","UnitCode","CreatedByAccountId")
SELECT x.title,
       CASE WHEN x.r2 < 0.4 THEN pg_temp.pick(ARRAY['Tuần lễ dịch vụ công','Chuyển đổi số','Khảo sát hài lòng']) END,
       x.body,
       CASE WHEN x.future THEN pg_temp.cfg('channel_inapp')::int
            WHEN x.r3 < 0.3 THEN pg_temp.cfg('channel_email')::int
            ELSE pg_temp.cfg('channel_inapp')::int END,
       CASE WHEN x.future OR x.r4 < 0.25 THEN pg_temp.cfg('mode_scheduled')::int
            ELSE pg_temp.cfg('mode_immediate')::int END,
       CASE WHEN x.future THEN now() + (1 + random() * 9) * interval '1 day'
            WHEN x.r4 < 0.25 THEN x.created + (1 + random() * 3) * interval '1 day'
            ELSE x.created END,
       'Asia/Ho_Chi_Minh',
       x.created,
       x.code,
       (SELECT a."Id" FROM "Accounts" a
         WHERE a."UnitCode" = x.code AND a."UserName" LIKE '%.ql%' AND x.g > 0
         ORDER BY random() LIMIT 1)
FROM (
  SELECT y.*,
         CASE WHEN y.future THEN now() - random() * interval '3 days'
              ELSE now() - (5 + random() * 55) * interval '1 day' END AS created
  FROM (
    SELECT u.code, g,
           pg_temp.pick(ARRAY['Phiếu của bạn sắp được gọi','Nhắc lịch hẹn','Hồ sơ đã được tiếp nhận','Kết quả giải quyết thủ tục','Thông báo từ trung tâm']) AS title,
           pg_temp.pick(ARRAY[
             'Vui lòng có mặt tại quầy khi có thông báo gọi số.',
             'Lịch hẹn của bạn sẽ diễn ra vào ngày mai, vui lòng đến đúng giờ.',
             'Hồ sơ của bạn đã được tiếp nhận và đang xử lý.',
             'Kết quả thủ tục đã sẵn sàng, mời bạn đến nhận.',
             'Trung tâm thông báo điều chỉnh lịch làm việc, mong bạn thông cảm.']) AS body,
           random() AS r2,
           random() AS r3,
           random() AS r4,
           (random() < 0.15) AS future
    FROM _units u
    CROSS JOIN generate_series(1, pg_temp.cfg('n_notifications_per_unit')::int) g
  ) y
) x;

INSERT INTO "NotificationRecipients"("NotificationId","CustomerId","Status","SentAt","ReadAt","ErrorMessage","RetryCount","LastAttemptAt")
SELECT s.id, s.customer_id,
       CASE WHEN s.future THEN pg_temp.cfg('rec_pending')::int
            WHEN s.r < 0.88 THEN pg_temp.cfg('rec_success')::int
            ELSE pg_temp.cfg('rec_failed')::int END,
       CASE WHEN NOT s.future AND s.r < 0.88 THEN s.send_at + interval '5 seconds' END,
       CASE WHEN NOT s.future AND s.r < 0.88 AND s.channel = pg_temp.cfg('channel_inapp')::int AND s.r2 < 0.6
            THEN LEAST(now(), s.send_at + (1 + s.r2 * 600) * interval '1 minute') END,
       CASE WHEN NOT s.future AND s.r >= 0.88
            THEN pg_temp.pick(ARRAY['Không gửi được: máy chủ từ chối kết nối',
                                    'Địa chỉ nhận không phản hồi',
                                    'Hết thời gian chờ khi gửi']) END,
       CASE WHEN NOT s.future AND s.r >= 0.88 THEN (random() * 2)::int ELSE 0 END,
       CASE WHEN NOT s.future THEN s.send_at + interval '5 seconds' END
FROM (
  SELECT n."Id" AS id, n."Channel" AS channel, n."SendAt" AS send_at, (n."SendAt" > now()) AS future,
         c.customer_id, random() AS r, random() AS r2
  FROM "Notifications" n
  CROSS JOIN LATERAL (
    SELECT uc.customer_id
    FROM _unit_customers uc
    WHERE uc.unit_code = n."UnitCode"
    ORDER BY random()
    LIMIT 5 + (n."Id" % 16)::int
  ) c
  WHERE n."Id" > pg_temp.cfg('notif_base')
) s;

-- ---------------------------------------------------------------------
-- 13. THỐNG KÊ
-- ---------------------------------------------------------------------
ANALYZE;

SELECT 'Services' AS bang, count(*) FROM "Services"
UNION ALL SELECT 'TicketNumberingRules', count(*) FROM "TicketNumberingRules"
UNION ALL SELECT 'Counters', count(*) FROM "Counters"
UNION ALL SELECT 'CounterService', count(*) FROM "CounterService"
UNION ALL SELECT 'Devices', count(*) FROM "Devices"
UNION ALL SELECT 'Accounts', count(*) FROM "Accounts"
UNION ALL SELECT 'AccountCounter', count(*) FROM "AccountCounter"
UNION ALL SELECT 'News', count(*) FROM "News"
UNION ALL SELECT 'NewsAttachments', count(*) FROM "NewsAttachments"
UNION ALL SELECT 'Customers', count(*) FROM "Customers"
UNION ALL SELECT 'CounterSessions', count(*) FROM "CounterSessions"
UNION ALL SELECT 'Tickets', count(*) FROM "Tickets"
UNION ALL SELECT 'TicketSequences', count(*) FROM "TicketSequences"
UNION ALL SELECT 'TicketHandling', count(*) FROM "TicketHandling"
UNION ALL SELECT 'Bookings', count(*) FROM "Bookings"
UNION ALL SELECT 'Notifications', count(*) FROM "Notifications"
UNION ALL SELECT 'NotificationRecipients', count(*) FROM "NotificationRecipients";

COMMIT;