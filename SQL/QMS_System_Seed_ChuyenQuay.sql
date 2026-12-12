-- =====================================================================
-- SEED DỮ LIỆU LỚN CHO qms_system (PostgreSQL)
-- Đơn vị dùng để seed: TT-HN (tiền tố HN) và TT-HCM (tiền tố HCM)
-- Chạy 1 lần duy nhất. Toàn bộ nằm trong 1 transaction: lỗi thì rollback hết.
--
-- Mật khẩu của mọi tài khoản/khách hàng seed = mật khẩu của tài khoản Admin đầu tiên
-- (copy PasswordHash từ admin nên không cần biết thuật toán hash).
--
-- QUAN TRỌNG: các enum đã đối chiếu với model:
--   Ticket:        Waiting=0, InProgress=1, Completed=2, Skipped=3, Cancelled=4, Transferred=5
--   TicketTransfer: Pending=0, Accepted=1, Rejected=2, AutoAccepted=3
--   CounterStatus: Inactive=0, Active=1 (GIẢ ĐỊNH - cần đối chiếu code)
--   TicketHandling: Assigned=0, Called=1, Serving=2, Completed=3, Transferred=4, Skipped=5
--   Service.CounterAssignmentMode: AtIssue=0 (phân quầy lúc cấp số), AtCall=1 (phân quầy lúc gọi)
--   TicketNumberingRule: Scope System=0 / Service=1; CodeSource ServiceCode=0 / Manual=1;
--                        CodePosition Prefix=0 / Suffix=1
--   CounterOperatingStatus: Offline=0, Processing=1, Closed=2, Paused=3
-- Các enum CHƯA đối chiếu (vẫn là giả định): Device.Status, Customer.Status,
--   News.Status, Booking.Status, Notification.Status/Channel.
--   Hãy kiểm tra lại với code trước khi chạy.
--
-- THỜI GIAN (giờ Việt Nam, UTC+7):
--   Giờ làm việc 08:00 đến 17:00, thứ 2 đến thứ 6.
--   Ca sáng 08:00 đến 12:30, ca chiều 12:30 đến 17:00 (thay ca liền nhau, bảng _shift).
--   Mọi phiên, phiếu, lịch hẹn trong quá khứ đều nằm trong giờ và ngày làm việc.
--   Dữ liệu "hôm nay" (phiên đang mở, số chờ, số đang gọi/phục vụ) CHỈ được tạo khi
--   chạy script trong giờ làm việc của ngày thường; chạy ngoài giờ thì không có.
--
-- PHÂN QUẦY: nhân viên được phân quầy khi cấp tài khoản (bảng AccountCounter).
--   Mỗi quầy có 2 nhân viên: ca sáng và ca chiều, thay ca nên không chồng giờ.
--   Nhân viên nv<N> làm ở quầy Q<N>, quay vòng nếu nhiều nhân viên hơn quầy.
--
-- TRẠNG THÁI QUẦY HÔM NAY (khi seed trong giờ làm việc), mỗi đơn vị:
--   Quầy chưa ai truy cập            -> Offline
--   Quầy có người, chưa mở quầy      -> Closed      (Q03, Q07)
--   Quầy có người, đang xử lý        -> Processing  (Q01, Q02, Q04, Q05, Q06, Q08)
--     Q01 có 1 số đã gọi (Called), Q05 có 1 số đang phục vụ (Serving),
--     Q02, Q04, Q06, Q08 rảnh để thử gọi số tiếp theo.
--
-- NHỊP ĐỘ XỬ LÝ: mỗi phiếu có một "khe" riêng trong phiên; gọi trong 10% đầu khe,
--   xử lý tối đa 50% khe, nên một quầy không bao giờ xử lý hai số cùng lúc và
--   phiếu luôn kết thúc trước khi hết phiên.
--
-- ĐÁNH SỐ PHIẾU: theo quy tắc cấp số (mục 1b và 11), định dạng 3 ký tự mã + 5 chữ số:
--   mỗi đơn vị có 1 quy tắc chung; một số dịch vụ có quy tắc riêng.
--   Bộ đếm TicketSequences được ghi sẵn theo ngày giờ Việt Nam để số cấp thật
--   sau khi seed tiếp nối đúng, không trùng số đã seed.
-- =====================================================================

BEGIN;

-- ---------------------------------------------------------------------
-- 0. THAM SỐ
-- ---------------------------------------------------------------------
CREATE TEMP TABLE _cfg (k text PRIMARY KEY, v bigint NOT NULL);

INSERT INTO _cfg(k, v) VALUES
  -- Số lượng dữ liệu (mỗi đơn vị)
  ('n_services_per_unit', 20),      -- tối đa 20 (có 20 tên dịch vụ mẫu)
  ('n_counters_per_unit', 15),
  ('n_devices_per_unit', 8),
  ('n_staff_per_unit', 30),         -- 2 nhân viên / quầy; phải <= 2 * n_counters_per_unit
                                   -- nv01..nv15 làm ca sáng, nv16..nv30 làm ca chiều
  ('n_admins_per_unit', 2),
  ('n_news_per_unit', 40),
  -- Số lượng dữ liệu (toàn hệ thống)
  ('n_customers', 5000),
  ('n_bookings', 4000),
  ('n_notifications', 8000),
  -- Lịch sử làm việc
  ('history_days', 45),             -- số ngày quá khứ có phiên làm việc
  ('tickets_per_session_min', 8),
  ('tickets_per_session_max', 14),
  ('open_sessions_per_unit', 8),    -- số quầy (Q01..Q08) có người truy cập hôm nay mỗi đơn vị
  ('feedback_percent', 40),
  -- Enum Counter
  ('counter_active', 1),
  ('op_offline', 0), ('op_processing', 1), ('op_closed', 2), ('op_paused', 3),
  -- Enum khác (GIẢ ĐỊNH - sửa theo code của bạn)
  ('device_active', 1), ('device_inactive', 0),
  ('customer_active', 1), ('customer_locked', 0),
  ('news_draft', 0), ('news_published', 1), ('news_hidden', 2),
  ('booking_booked', 0), ('booking_checked_in', 1), ('booking_cancelled', 2), ('booking_expired', 3),
  -- Enum Ticket (đã đối chiếu model)
  ('ticket_waiting', 0), ('ticket_serving', 1), ('ticket_completed', 2), ('ticket_skipped', 3), ('ticket_cancelled', 4),
  -- Enum TicketHandling (đã đối chiếu model)
  ('handling_assigned', 0), ('handling_called', 1), ('handling_serving', 2), ('handling_completed', 3),
  ('handling_transferred', 4), ('handling_skipped', 5),
  -- Chuyển quầy (TicketTransferStatus và CounterStatus cần đối chiếu code)
  ('counter_inactive', 0),
  ('ticket_transferred', 5),
  ('transfer_pending', 0), ('transfer_accepted', 1), ('transfer_rejected', 2), ('transfer_auto_accepted', 3),
  ('transfer_pending_ttl_minutes', 60),
  ('history_transfer_percent', 6),
  -- Enum Notification (GIẢ ĐỊNH)
  ('notif_pending', 0), ('notif_sent', 1), ('notif_failed', 2),
  ('notif_channel_max', 2);        -- Channel nhận giá trị 0..notif_channel_max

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

CREATE FUNCTION pg_temp.rating() RETURNS smallint LANGUAGE sql VOLATILE AS $$
  SELECT (CASE WHEN r < 0.55 THEN 5 WHEN r < 0.80 THEN 4 WHEN r < 0.90 THEN 3 WHEN r < 0.96 THEN 2 ELSE 1 END)::smallint
  FROM (SELECT random() AS r) x
$$;

-- Thời điểm hiện tại theo giờ Việt Nam (không dùng current_date vì phụ thuộc múi giờ của DB)
--   working    : đang trong giờ làm việc (thứ 2 đến thứ 6, 08:00 đến 17:00)
--   open_shift : ca đang làm việc (1 = sáng, 2 = chiều)
CREATE TEMP TABLE _now AS
SELECT d.today, d.t AS now_time,
       (extract(isodow FROM d.today) < 6
         AND d.t >= time '08:00' AND d.t < time '17:00') AS working,
       CASE WHEN d.t < time '12:30' THEN 1 ELSE 2 END AS open_shift
FROM (SELECT (now() AT TIME ZONE 'Asia/Ho_Chi_Minh')::date AS today,
             (now() AT TIME ZONE 'Asia/Ho_Chi_Minh')::time AS t) d;

-- Ca làm việc, thay ca liền nhau, phủ đúng 08:00 đến 17:00
CREATE TEMP TABLE _shift (shift_no int PRIMARY KEY, st time NOT NULL, en time NOT NULL);
INSERT INTO _shift VALUES (1, time '08:00', time '12:30'), (2, time '12:30', time '17:00');

-- Các ngày làm việc trong quá khứ (thứ 2 đến thứ 6)
CREATE TEMP TABLE _workdays AS
SELECT d::date AS d
FROM _now n
CROSS JOIN generate_series((n.today - pg_temp.cfg('history_days')::int)::timestamp,
                           (n.today - 1)::timestamp, interval '1 day') AS d
WHERE extract(isodow FROM d) < 6;

-- Chặn chạy trùng
DO $$
BEGIN
  IF EXISTS (SELECT 1 FROM "Services" WHERE "Code" LIKE 'HN-DV%' OR "Code" LIKE 'HCM-DV%') THEN
    RAISE EXCEPTION 'Dữ liệu seed đã tồn tại. Xóa dữ liệu seed cũ trước khi chạy lại.';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM "Accounts" a JOIN "Roles" r ON r."Id" = a."RoleId" WHERE r."Name" = 'Admin') THEN
    RAISE EXCEPTION 'Không tìm thấy tài khoản nào thuộc role Admin để lấy PasswordHash.';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM "Units" WHERE lower("Code") IN ('tt-hn', 'tt-hcm')) THEN
    RAISE EXCEPTION 'Không có đơn vị tt-hn / tt-hcm (không phân biệt hoa thường).';
  END IF;
END $$;

-- DbSeeder chỉ tạo role Admin: tạo role Nhân viên (chưa có quyền) nếu chưa có.
-- Sau khi seed, vào hệ thống gán quyền cho role này.
INSERT INTO "Roles"("Name","Description","ListPermission")
SELECT 'Nhân viên', 'Nhân viên quầy', '{}'::varchar(10)[]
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
-- Chỉ seed cho đơn vị nào đang tồn tại (1 hoặc 2 đơn vị)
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
       (random() < 0.3)::int,                       -- CounterAssignmentMode: 0 AtIssue (70%), 1 AtCall (30%)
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
--    OperatingStatus mặc định Offline (chưa ai truy cập), sẽ cập nhật theo phiên ở mục 7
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
-- 4. TÀI KHOẢN NHÂN VIÊN
--    Username: hn.nv01 ... | nhân viên nv<N> làm ở quầy Q<N>
-- ---------------------------------------------------------------------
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

-- Nhân viên + quầy được phân + ca làm (1 = sáng, 2 = chiều)
--   c_idx: số thứ tự quầy (1..n_counters_per_unit), quay vòng nếu nhiều nhân viên hơn quầy
CREATE TEMP TABLE _staff AS
SELECT s.account_id, s.unit_code, s.n, s.c_idx,
       s.prefix || '-Q' || lpad(s.c_idx::text, 2, '0') AS counter_code,
       CASE WHEN s.n <= pg_temp.cfg('n_counters_per_unit') THEN 1 ELSE 2 END AS shift_no
FROM (
  SELECT a."Id" AS account_id, a."UnitCode" AS unit_code, u.prefix,
         right(a."UserName", 2)::int AS n,
         (((right(a."UserName", 2)::int - 1) % pg_temp.cfg('n_counters_per_unit')::int) + 1)::int AS c_idx
  FROM "Accounts" a
  JOIN _units u ON u.code = a."UnitCode"
  WHERE a."UserName" LIKE lower(u.prefix) || '.nv%'
) s;

-- Phân quầy cho nhân viên (quan hệ nhiều-nhiều)
INSERT INTO "AccountCounter"("AccountsId","CountersCode")
SELECT account_id, counter_code FROM _staff;

-- ---------------------------------------------------------------------
-- 5. TIN TỨC
-- ---------------------------------------------------------------------
INSERT INTO "News"(
    "Title",
    "Content",
    "Status",
    "CreatedAt",
    "PublishedAt",
    "Attachments",
    "UnitCode",
    "PostedByAccountId"
)
SELECT
    x.title,
    x.content,
    x.status,
    x.created,
    CASE
        WHEN x.status = pg_temp.cfg('news_published')::int
        THEN x.created + interval '1 hour'
    END,
    '{}'::bytea[],
    x.code,
    (
        SELECT a."Id"
        FROM "Accounts" a
        WHERE a."UnitCode" = x.code
        ORDER BY random()
        LIMIT 1
    )
FROM (
    SELECT
        u.code,
        g,
        pg_temp.pick(ARRAY[
            'Thông báo lịch làm việc',
            'Hướng dẫn thủ tục',
            'Thông báo bảo trì hệ thống',
            'Điều chỉnh giờ tiếp nhận hồ sơ',
            'Công khai quy trình giải quyết'
        ]) || ' số ' || g || '/' || u.prefix AS title,

        'Nội dung thông báo số ' || g || ' của ' || u.code ||
        '. Người dân vui lòng theo dõi để thực hiện thủ tục thuận lợi, đúng quy định.' AS content,

        CASE
            WHEN r < 0.70 THEN pg_temp.cfg('news_published')::int
            WHEN r < 0.85 THEN pg_temp.cfg('news_draft')::int
            ELSE pg_temp.cfg('news_hidden')::int
        END AS status,

        now() - random() * interval '90 days' AS created

    FROM _units u
    CROSS JOIN generate_series(
        1,
        pg_temp.cfg('n_news_per_unit')::int
    ) g
    CROSS JOIN LATERAL (SELECT random() AS r) rr
) x;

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
--    7a. Lịch sử: mỗi nhân viên làm đúng ca của mình trong 08:00 đến 17:00 (ngày làm việc),
--        thay ca không chồng giờ, đã kết thúc
--    7b. Hôm nay: chỉ khi đang trong giờ làm việc, nhân viên của ca hiện tại truy cập quầy
--    7c. Đồng bộ Counter.OperatingStatus theo phiên:
--        có người + chưa mở quầy = Closed, có người + đã mở = Processing, không ai = Offline
-- ---------------------------------------------------------------------
INSERT INTO _cfg(k, v) SELECT 'session_base', COALESCE(max("Id"), 0) FROM "CounterSessions";

INSERT INTO "CounterSessions"("StartedAt","EndedAt","AccountId","CounterCode")
SELECT pg_temp.local_ts(w.d, sh.st) + random() * interval '10 minutes',
       pg_temp.local_ts(w.d, sh.en) - random() * interval '10 minutes',
       st.account_id,
       st.counter_code
FROM _staff st
JOIN _shift sh ON sh.shift_no = st.shift_no
CROSS JOIN _workdays w
WHERE random() > 0.05;                  -- ~5% ca nghỉ

INSERT INTO "CounterSessions"("StartedAt","EndedAt","AccountId","CounterCode")
SELECT GREATEST(pg_temp.local_ts(n.today, sh.st), now() - (1 + random() * 3) * interval '1 hour'),
       NULL, st.account_id, st.counter_code
FROM _staff st
JOIN _now n ON n.working AND st.shift_no = n.open_shift
JOIN _shift sh ON sh.shift_no = st.shift_no
WHERE st.c_idx <= pg_temp.cfg('open_sessions_per_unit');   -- mỗi quầy tối đa 1 người đang mở phiên

-- 7c. Q03, Q07 đóng quầy; Q06 ngưng nhận số; các quầy còn lại có người thì đang xử lý.
--     Quầy không có người truy cập giữ nguyên Offline (mặc định lúc tạo quầy).
UPDATE "Counters" c
SET "OperatingStatus" = CASE
    WHEN st.c_idx % 4 = 3 THEN pg_temp.cfg('op_closed')::int
    WHEN st.c_idx = 6     THEN pg_temp.cfg('op_paused')::int
    ELSE pg_temp.cfg('op_processing')::int
END
FROM "CounterSessions" s
JOIN _staff st ON st.account_id = s."AccountId"
WHERE s."EndedAt" IS NULL AND s."CounterCode" = c."Code";

-- Q15 không hoạt động (để thử trường hợp quầy nhận không hoạt động).
UPDATE "Counters"
SET "Status" = pg_temp.cfg('counter_inactive')::int
WHERE "Code" IN (SELECT prefix || '-Q15' FROM _units);

-- ---------------------------------------------------------------------
-- 8. PHIẾU + XỬ LÝ + ĐÁNH GIÁ cho các phiên đã kết thúc
--    Mỗi phiếu có một khe (slot) riêng trong phiên:
--      gọi trong 10% đầu khe, gọi lại tối đa 2 lần cách nhau 90 giây,
--      xử lý tối đa 50% khe => các phiếu cùng quầy không chồng giờ,
--      phiếu luôn kết thúc trước khi hết phiên.
--    Phiếu được cấp khi quầy đã mở phiên (không trước giờ bắt đầu phiên, nên không trước 08:00).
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
       extract(epoch FROM (st.s_end - st.s_start)) / st.cnt AS slot_sec,
       (1 + (random() < 0.2)::int + (random() < 0.05)::int) AS call_count,
       (random() < 0.06) AS no_show
FROM _stage st JOIN "Services" sv ON sv."Code" = st.service_code;

CREATE TEMP TABLE _tl2 AS
SELECT x.*,
       x.s_start + ((x.k - 1) * x.slot_sec + random() * 0.1 * x.slot_sec) * interval '1 second' AS called_at
FROM _tl1 x;

CREATE TEMP TABLE _tl3 AS
SELECT t.*,
       t.started_at + LEAST(t.avg_sec * (0.6 + random() * 0.8), t.slot_sec * 0.5) * interval '1 second' AS ended_at,
       GREATEST(t.s_start, t.called_at - (3 + random() * 40) * interval '1 minute') AS issued_at
FROM (
  SELECT x.*,
         x.called_at + (x.call_count - 1) * interval '90 seconds' AS last_called_at,
         x.called_at + (x.call_count - 1) * interval '90 seconds'
           + (20 + random() * 40) * interval '1 second' AS started_at
  FROM _tl2 x
) t;

INSERT INTO _cfg(k, v) SELECT 'ticket_base', COALESCE(max("Id"), 0) FROM "Tickets";
INSERT INTO _cfg(k, v) SELECT 'handling_base', COALESCE(max("Id"), 0) FROM "TicketHandling";

-- Khách vắng mặt khi được gọi -> Ticket = Skipped, Handling = Skipped
-- Number tạm là '' và được đánh số theo quy tắc cấp số ở mục 11
INSERT INTO "Tickets"("Id","Number","Status","ReasonCancelled","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT pg_temp.cfg('ticket_base') + n,
       '',
       CASE WHEN no_show THEN pg_temp.cfg('ticket_skipped')::int ELSE pg_temp.cfg('ticket_completed')::int END,
       CASE WHEN no_show THEN 'Khách vắng mặt khi được gọi' END,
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

INSERT INTO "TicketFeedbacks"("StaffAttitudeRating","ProcessingTimeRating","FacilitiesRating","OverallSatisfactionRating","Comment","CreatedAt","TicketHandlingId")
SELECT pg_temp.rating(), pg_temp.rating(), pg_temp.rating(), pg_temp.rating(),
       CASE WHEN random() < 0.3 THEN pg_temp.pick(ARRAY[
         'Cán bộ nhiệt tình, hướng dẫn rõ ràng.',
         'Thời gian chờ hơi lâu nhưng được giải quyết nhanh.',
         'Cơ sở vật chất sạch sẽ, thoáng mát.',
         'Cần thêm nhân viên vào giờ cao điểm.',
         'Hài lòng với dịch vụ.',
         'Quy trình còn rườm rà.']) END,
       LEAST(now(), ended_at + (1 + random() * 30) * interval '1 minute'),
       pg_temp.cfg('handling_base') + n
FROM _tl3
WHERE NOT no_show AND random() * 100 < pg_temp.cfg('feedback_percent');

-- Đồng bộ identity sau khi chèn Id tường minh
SELECT setval(pg_get_serial_sequence('public."Tickets"', 'Id'), (SELECT max("Id") FROM "Tickets"));
SELECT setval(pg_get_serial_sequence('public."TicketHandling"', 'Id'), (SELECT max("Id") FROM "TicketHandling"));

-- ---------------------------------------------------------------------
-- 9. PHIẾU HỦY, SỐ ĐANG CHỜ, SỐ ĐANG GỌI/PHỤC VỤ
-- ---------------------------------------------------------------------
-- 9a. Phiếu bị hủy ~3% tổng số phiếu đã xử lý (không qua quầy):
--     chỉ ngày làm việc, giờ cấp 08:00 đến 16:30 nên xử lý xong trước 17:00
INSERT INTO "Tickets"("Number","Status","ReasonCancelled","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT '',
       pg_temp.cfg('ticket_cancelled')::int,
       pg_temp.pick(ARRAY['Khách hàng hủy phiếu','Hồ sơ chưa đủ điều kiện','Khách rời đi trước khi được gọi','Hết giờ làm việc']),
       x.issued,
       x.issued + (2 + random() * 20) * interval '1 minute',
       (SELECT sv.code FROM _svc sv WHERE sv.rn = x.idx),
       NULL
FROM (
  SELECT pg_temp.local_ts(wd.d, time '08:00' + random() * interval '8 hours 30 minutes') AS issued,
         1 + floor(random() * (SELECT count(*) FROM _svc))::int AS idx
  FROM generate_series(1, (SELECT count(*) FROM _stage)::int * 3 / 100) AS g(i)
  CROSS JOIN LATERAL (SELECT d FROM _workdays WHERE g.i > 0 ORDER BY random() LIMIT 1) wd
) x;

-- 9b. Số đang chờ hôm nay (4 số / dịch vụ).
--     Chỉ dịch vụ có ít nhất 1 quầy đang xử lý phục vụ mới cấp được số
--     (chỉ có khi seed trong giờ làm việc).
CREATE TEMP TABLE _issuable AS
SELECT sv.code, svc."CounterAssignmentMode" AS mode
FROM _svc sv
JOIN "Services" svc ON svc."Code" = sv.code
WHERE EXISTS (
  SELECT 1
  FROM "CounterService" cs
  JOIN "Counters" c ON c."Code" = cs."CountersCode"
  WHERE cs."ServicesCode" = sv.code
    AND c."OperatingStatus" = pg_temp.cfg('op_processing')::int);

INSERT INTO _cfg(k, v) SELECT 'ticket_base_w', COALESCE(max("Id"), 0) FROM "Tickets";
INSERT INTO _cfg(k, v) SELECT 'handling_base_w', COALESCE(max("Id"), 0) FROM "TicketHandling";

CREATE TEMP TABLE _wait AS
SELECT row_number() OVER (ORDER BY sv.code, g.k) AS n,
       sv.code AS service_code, sv.mode,
       -- Không cấp trước lúc có quầy đang xử lý phục vụ dịch vụ này đã mở phiên
       GREATEST(
         (SELECT min(s."StartedAt")
            FROM "CounterSessions" s
            JOIN "CounterService" cs ON cs."CountersCode" = s."CounterCode"
            JOIN "Counters" c ON c."Code" = s."CounterCode"
           WHERE s."EndedAt" IS NULL
             AND cs."ServicesCode" = sv.code
             AND c."OperatingStatus" = pg_temp.cfg('op_processing')::int),
         now() - (1 + random() * 89) * interval '1 minute') AS issued_at
FROM _issuable sv CROSS JOIN generate_series(1, 4) AS g(k);

INSERT INTO "Tickets"("Id","Number","Status","ReasonCancelled","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT pg_temp.cfg('ticket_base_w') + n, '', pg_temp.cfg('ticket_waiting')::int, NULL,
       issued_at, NULL, service_code, NULL
FROM _wait;

-- Dịch vụ phân quầy lúc cấp số (AtIssue = 0): số chờ đã thuộc 1 quầy đang xử lý (Assigned).
-- Dịch vụ phân quầy lúc gọi (AtCall = 1): không có handling, quầy được phân khi gọi số.
INSERT INTO "TicketHandling"("Id","Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_base_w') + w.n, pg_temp.cfg('handling_assigned')::int, 0,
       NULL, NULL, NULL, NULL,
       pg_temp.cfg('ticket_base_w') + w.n, x.code, NULL, NULL
FROM _wait w
CROSS JOIN LATERAL (
  SELECT c."Code" AS code
  FROM "CounterService" cs
  JOIN "Counters" c ON c."Code" = cs."CountersCode"
  WHERE cs."ServicesCode" = w.service_code
    AND c."OperatingStatus" = pg_temp.cfg('op_processing')::int
    AND w.n > 0
  ORDER BY random() LIMIT 1
) x
WHERE w.mode = 0;

-- 9c. Số đang gọi/phục vụ ở các quầy đang xử lý:
--     quầy số lẻ có số (Q01 đã gọi = Called, quầy còn lại đang phục vụ = Serving),
--     quầy số chẵn để rảnh, quầy đang đóng thì không có số.
CREATE TEMP TABLE _open AS
SELECT row_number() OVER (ORDER BY s."Id") AS n, s."Id" AS session_id,
       s."CounterCode" AS counter_code, st.c_idx,
       GREATEST(s."StartedAt", now() - interval '20 minutes') AS issued_at,
       GREATEST(s."StartedAt", now() - interval '8 minutes')  AS called_at,
       GREATEST(s."StartedAt", now() - interval '6 minutes')  AS started_at,
       (SELECT cs."ServicesCode" FROM "CounterService" cs
         WHERE cs."CountersCode" = s."CounterCode" ORDER BY random() LIMIT 1) AS service_code
FROM "CounterSessions" s
JOIN _staff st ON st.account_id = s."AccountId"
JOIN "Counters" c ON c."Code" = s."CounterCode"
WHERE s."EndedAt" IS NULL AND s."Id" > pg_temp.cfg('session_base')
  AND c."OperatingStatus" = pg_temp.cfg('op_processing')::int
  AND st.c_idx % 2 = 1;

INSERT INTO _cfg(k, v) SELECT 'ticket_base2', COALESCE(max("Id"), 0) FROM "Tickets";
INSERT INTO _cfg(k, v) SELECT 'handling_base2', COALESCE(max("Id"), 0) FROM "TicketHandling";

INSERT INTO "Tickets"("Id","Number","Status","ReasonCancelled","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT pg_temp.cfg('ticket_base2') + n, '', pg_temp.cfg('ticket_serving')::int, NULL,
       issued_at, NULL, service_code, NULL
FROM _open;

INSERT INTO "TicketHandling"("Id","Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_base2') + n,
       CASE WHEN c_idx = 1 THEN pg_temp.cfg('handling_called')::int ELSE pg_temp.cfg('handling_serving')::int END,
       1,
       called_at,
       called_at,
       CASE WHEN c_idx = 1 THEN NULL ELSE started_at END,
       NULL,
       pg_temp.cfg('ticket_base2') + n, counter_code, session_id, NULL
FROM _open;

SELECT setval(pg_get_serial_sequence('public."Tickets"', 'Id'), (SELECT max("Id") FROM "Tickets"));
SELECT setval(pg_get_serial_sequence('public."TicketHandling"', 'Id'), (SELECT max("Id") FROM "TicketHandling"));

-- ---------------------------------------------------------------------
-- 9d. CHUYỂN QUẦY HÔM NAY
-- ---------------------------------------------------------------------
CREATE TEMP TABLE _xs (scn text, from_idx int, to_idx int, n_tickets int, kind text);
INSERT INTO _xs VALUES
 ('P1', 2, 4, 2, 'pending'),
 ('P2', 8, 4, 1, 'pending'),
 ('P3', 8, 5, 1, 'pending'),
 ('P4', 8, 6, 1, 'expired'),
 ('R1', 2, 5, 1, 'accepted'),
 ('R2', 4, 2, 1, 'rejected');

-- Chỉ tạo khi cả quầy gửi và quầy nhận đều có phiên mở.
CREATE TEMP TABLE _xt AS
SELECT row_number() OVER (ORDER BY u.code, x.scn, g.k) AS n,
       x.kind,
       u.prefix || '-Q' || lpad(x.from_idx::text, 2, '0') AS from_code,
       u.prefix || '-Q' || lpad(x.to_idx::text, 2, '0') AS to_code,
       fs."Id" AS from_session, fs."StartedAt" AS from_start, fs."AccountId" AS from_account,
       ts."Id" AS to_session, ts."AccountId" AS to_account
FROM _units u
CROSS JOIN _xs x
CROSS JOIN LATERAL generate_series(1, x.n_tickets) AS g(k)
JOIN "CounterSessions" fs
  ON fs."CounterCode" = u.prefix || '-Q' || lpad(x.from_idx::text, 2, '0')
 AND fs."EndedAt" IS NULL
JOIN "CounterSessions" ts
  ON ts."CounterCode" = u.prefix || '-Q' || lpad(x.to_idx::text, 2, '0')
 AND ts."EndedAt" IS NULL;

CREATE TEMP TABLE _xt2 AS
SELECT t.*,
       (SELECT cs."ServicesCode" FROM "CounterService" cs
         WHERE cs."CountersCode" = t.from_code ORDER BY random() LIMIT 1) AS service_code,
       CASE t.kind WHEN 'expired' THEN now() - interval '130 seconds'
                   WHEN 'pending' THEN now() - interval '40 seconds'
                   ELSE now() - interval '4 minutes' END AS req_at
FROM _xt t;

-- Quầy nhận phải phục vụ dịch vụ của phiếu.
INSERT INTO "CounterService"("CountersCode","ServicesCode")
SELECT DISTINCT to_code, service_code FROM _xt2
WHERE service_code IS NOT NULL
ON CONFLICT DO NOTHING;

INSERT INTO _cfg(k, v) SELECT 'xt_count', count(*) FROM _xt2;
INSERT INTO _cfg(k, v) SELECT 'ticket_base3', COALESCE(max("Id"), 0) FROM "Tickets";
INSERT INTO _cfg(k, v) SELECT 'handling_base3', COALESCE(max("Id"), 0) FROM "TicketHandling";

-- Phiếu đang chờ chuyển (Transferred) hoặc đã quay về hàng chờ (Waiting).
INSERT INTO "Tickets"("Id","Number","Status","ReasonCancelled","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT pg_temp.cfg('ticket_base3') + n, '',
       CASE WHEN kind IN ('pending', 'expired')
            THEN pg_temp.cfg('ticket_transferred')::int
            ELSE pg_temp.cfg('ticket_waiting')::int END,
       NULL, GREATEST(from_start, req_at - interval '15 minutes'),
       NULL, service_code, NULL
FROM _xt2
WHERE service_code IS NOT NULL;

-- Handling cũ của quầy gửi: đã chuyển đi.
INSERT INTO "TicketHandling"("Id","Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_base3') + n, pg_temp.cfg('handling_transferred')::int, 1,
       GREATEST(from_start, req_at - interval '5 minutes'),
       GREATEST(from_start, req_at - interval '5 minutes'),
       NULL, req_at, pg_temp.cfg('ticket_base3') + n,
       from_code, from_session, NULL
FROM _xt2
WHERE service_code IS NOT NULL;

-- Handling mới: quầy nhận nếu Accepted, quay về quầy gửi nếu Rejected.
-- CounterSessionId được gán theo phiên đang mở tương ứng.
INSERT INTO "TicketHandling"("Id","Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_base3') + pg_temp.cfg('xt_count') + n,
       pg_temp.cfg('handling_assigned')::int, 0,
       NULL, NULL, NULL, NULL,
       pg_temp.cfg('ticket_base3') + n,
       CASE WHEN kind = 'accepted' THEN to_code ELSE from_code END,
       CASE WHEN kind = 'accepted' THEN to_session ELSE from_session END,
       CASE WHEN kind = 'accepted' THEN pg_temp.cfg('handling_base3') + n END
FROM _xt2
WHERE kind IN ('accepted', 'rejected')
  AND service_code IS NOT NULL;

INSERT INTO "TicketTransfers"("Status","RequestedAt","ExpiresAt","RespondedAt","RejectReason","TicketId","FromHandlingId","FromCounterCode","ToCounterCode","RequestedByAccountId","RespondedByAccountId")
SELECT CASE kind WHEN 'accepted' THEN pg_temp.cfg('transfer_accepted')::int
                 WHEN 'rejected' THEN pg_temp.cfg('transfer_rejected')::int
                 ELSE pg_temp.cfg('transfer_pending')::int END,
       req_at,
       CASE WHEN kind = 'pending'
            THEN now() + pg_temp.cfg('transfer_pending_ttl_minutes') * interval '1 minute'
            ELSE req_at + interval '120 seconds' END,
       CASE WHEN kind IN ('accepted', 'rejected') THEN req_at + interval '40 seconds' END,
       CASE WHEN kind = 'rejected' THEN 'Quầy đang quá tải' END,
       pg_temp.cfg('ticket_base3') + n,
       pg_temp.cfg('handling_base3') + n,
       from_code, to_code, from_account,
       CASE WHEN kind IN ('accepted', 'rejected') THEN to_account END
FROM _xt2
WHERE service_code IS NOT NULL;

SELECT setval(pg_get_serial_sequence('public."Tickets"', 'Id'), (SELECT max("Id") FROM "Tickets"));
SELECT setval(pg_get_serial_sequence('public."TicketHandling"', 'Id'), (SELECT max("Id") FROM "TicketHandling"));

-- ---------------------------------------------------------------------
-- 9e. CHUYỂN QUẦY TRONG LỊCH SỬ
-- ---------------------------------------------------------------------
CREATE TEMP TABLE _hx1 AS
SELECT s.n, s.session_id AS from_session, s.counter_code AS from_code, s.service_code,
       s.started_at, s.ended_at, s.s_end,
       (s.ended_at - s.started_at) AS dur,
       CASE WHEN s.r < 0.50 THEN 'accepted'
            WHEN s.r < 0.75 THEN 'auto' ELSE 'rejected' END AS kind,
       c.code AS to_code,
       s.started_at + (s.ended_at - s.started_at) * 0.3 AS t_req
FROM (
    SELECT t.*, random() AS r
    FROM _tl3 t
    WHERE NOT t.no_show AND t.k < t.cnt
      AND random() * 100 < pg_temp.cfg('history_transfer_percent')
) s
CROSS JOIN LATERAL (
    SELECT cs."CountersCode" AS code
    FROM "CounterService" cs
    WHERE cs."ServicesCode" = s.service_code
      AND cs."CountersCode" <> s.counter_code
    ORDER BY random() LIMIT 1
) c;

CREATE TEMP TABLE _hx2 AS
SELECT h.*,
       CASE WHEN h.kind = 'auto' THEN h.t_req + interval '120 seconds'
            ELSE h.t_req + (5 + random() * 60) * interval '1 second' END AS t_resp
FROM _hx1 h;

CREATE TEMP TABLE _hx3 AS
SELECT h.*,
       h.t_resp + interval '60 seconds' AS b_start,
       h.t_resp + interval '60 seconds' + h.dur AS b_end
FROM _hx2 h;

-- Phiên quầy nhận phải bao trùm lúc phản hồi và (nếu nhận) toàn bộ thời gian xử lý.
-- Nếu bị từ chối, phiên quầy gửi cũng phải bao trùm handling quay về.
CREATE TEMP TABLE _hx4 AS
SELECT h.*, fs."AccountId" AS from_account,
       ts."Id" AS to_session, ts."AccountId" AS to_account
FROM _hx3 h
JOIN "CounterSessions" fs ON fs."Id" = h.from_session
CROSS JOIN LATERAL (
    SELECT s."Id", s."AccountId"
    FROM "CounterSessions" s
    WHERE s."CounterCode" = h.to_code
      AND s."EndedAt" IS NOT NULL
      AND s."Id" > pg_temp.cfg('session_base')
      AND s."StartedAt" <= h.t_resp
      AND s."EndedAt" >= CASE WHEN h.kind = 'rejected' THEN h.t_resp ELSE h.b_end END
    LIMIT 1
) ts
WHERE h.kind <> 'rejected'
   OR (fs."StartedAt" <= h.b_start AND fs."EndedAt" >= h.b_end);

INSERT INTO _cfg(k, v) SELECT 'handling_base4', COALESCE(max("Id"), 0) FROM "TicketHandling";

-- Handling mới đã hoàn tất: quầy nhận nếu tiếp nhận, quầy gửi nếu bị từ chối.
INSERT INTO "TicketHandling"("Id","Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_base4') + n, pg_temp.cfg('handling_completed')::int, 1,
       t_resp + interval '20 seconds', t_resp + interval '20 seconds',
       b_start, b_end, pg_temp.cfg('ticket_base') + n,
       CASE WHEN kind = 'rejected' THEN from_code ELSE to_code END,
       CASE WHEN kind = 'rejected' THEN from_session ELSE to_session END,
       CASE WHEN kind <> 'rejected' THEN pg_temp.cfg('handling_base') + n END
FROM _hx4;

-- Handling cũ đã chuyển đi.
UPDATE "TicketHandling" h
SET "Status" = pg_temp.cfg('handling_transferred')::int,
    "EndedAt" = x.t_req
FROM _hx4 x
WHERE h."Id" = pg_temp.cfg('handling_base') + x.n;

UPDATE "Tickets" t
SET "CompletedAt" = x.b_end
FROM _hx4 x
WHERE t."Id" = pg_temp.cfg('ticket_base') + x.n;

UPDATE "TicketFeedbacks" f
SET "TicketHandlingId" = pg_temp.cfg('handling_base4') + x.n,
    "CreatedAt" = LEAST(now(), x.b_end + (1 + random() * 30) * interval '1 minute')
FROM _hx4 x
WHERE f."TicketHandlingId" = pg_temp.cfg('handling_base') + x.n;

INSERT INTO "TicketTransfers"("Status","RequestedAt","ExpiresAt","RespondedAt","RejectReason","TicketId","FromHandlingId","FromCounterCode","ToCounterCode","RequestedByAccountId","RespondedByAccountId")
SELECT CASE kind WHEN 'accepted' THEN pg_temp.cfg('transfer_accepted')::int
                 WHEN 'auto' THEN pg_temp.cfg('transfer_auto_accepted')::int
                 ELSE pg_temp.cfg('transfer_rejected')::int END,
       t_req, t_req + interval '120 seconds', t_resp,
       CASE WHEN kind = 'rejected'
            THEN pg_temp.pick(ARRAY['Quầy đang quá tải','Hết giờ nhận hồ sơ','Chưa có nhân viên phụ trách dịch vụ này']) END,
       pg_temp.cfg('ticket_base') + n,
       pg_temp.cfg('handling_base') + n,
       from_code, to_code, from_account,
       CASE WHEN kind <> 'auto' THEN to_account END
FROM _hx4;

SELECT setval(pg_get_serial_sequence('public."TicketHandling"', 'Id'), (SELECT max("Id") FROM "TicketHandling"));

-- ---------------------------------------------------------------------
-- 10. LỊCH HẸN (chỉ khung giờ trong ngày làm việc)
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
         pg_temp.local_ts((SELECT today FROM _now) + ((random() * 44)::int - 30),
                          time '08:00' + ((random() * 16)::int) * interval '30 minutes') AS slot,
         (pg_temp.cfg('cust_min') + floor(random() * (pg_temp.cfg('cust_max') - pg_temp.cfg('cust_min') + 1)))::int AS cust,
         1 + floor(random() * (SELECT count(*) FROM _svc))::int AS idx
  FROM generate_series(1, pg_temp.cfg('n_bookings')::int) i
) b
WHERE extract(isodow FROM b.slot AT TIME ZONE 'Asia/Ho_Chi_Minh') < 6;   -- bỏ khung giờ cuối tuần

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
-- 12. THÔNG BÁO
-- ---------------------------------------------------------------------
INSERT INTO "Notifications"("Title","Body","Channel","Status","CreatedAt","SentAt","ReadAt","CustomerId","CreatedByAccountId")
SELECT x.title, x.body, x.channel, x.status, x.created,
       CASE WHEN x.status = pg_temp.cfg('notif_sent')::int THEN x.created + interval '5 seconds' END,
       CASE WHEN x.status = pg_temp.cfg('notif_sent')::int AND x.r2 < 0.6
            THEN LEAST(now(), x.created + (1 + x.r3 * 600) * interval '1 minute') END,
       x.cust,
       CASE WHEN x.r3 < 0.5 THEN (SELECT a."Id" FROM "Accounts" a WHERE a."UserName" LIKE '%.ql%' AND x.i > 0 ORDER BY random() LIMIT 1) END
FROM (
  SELECT i,
         pg_temp.pick(ARRAY['Phiếu của bạn sắp được gọi','Nhắc lịch hẹn','Hồ sơ đã được tiếp nhận','Kết quả giải quyết thủ tục','Thông báo từ trung tâm']) AS title,
         pg_temp.pick(ARRAY[
           'Vui lòng có mặt tại quầy khi có thông báo gọi số.',
           'Lịch hẹn của bạn sẽ diễn ra vào ngày mai, vui lòng đến đúng giờ.',
           'Hồ sơ của bạn đã được tiếp nhận và đang xử lý.',
           'Kết quả thủ tục đã sẵn sàng, mời bạn đến nhận.',
           'Trung tâm thông báo điều chỉnh lịch làm việc, mong bạn thông cảm.']) AS body,
         floor(random() * (pg_temp.cfg('notif_channel_max') + 1))::int AS channel,
         (CASE WHEN r < 0.85 THEN pg_temp.cfg('notif_sent')::int
               WHEN r < 0.95 THEN pg_temp.cfg('notif_pending')::int
               ELSE pg_temp.cfg('notif_failed')::int END) AS status,
         now() - random() * interval '60 days' AS created,
         random() AS r2,
         random() AS r3,
         (pg_temp.cfg('cust_min') + floor(random() * (pg_temp.cfg('cust_max') - pg_temp.cfg('cust_min') + 1)))::int AS cust
  FROM generate_series(1, pg_temp.cfg('n_notifications')::int) i
  CROSS JOIN LATERAL (SELECT random() AS r) rr
) x;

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
UNION ALL SELECT 'News', count(*) FROM "News"
UNION ALL SELECT 'Customers', count(*) FROM "Customers"
UNION ALL SELECT 'CounterSessions', count(*) FROM "CounterSessions"
UNION ALL SELECT 'Tickets', count(*) FROM "Tickets"
UNION ALL SELECT 'TicketSequences', count(*) FROM "TicketSequences"
UNION ALL SELECT 'TicketHandling', count(*) FROM "TicketHandling"
UNION ALL SELECT 'TicketFeedbacks', count(*) FROM "TicketFeedbacks"
UNION ALL SELECT 'TicketTransfers', count(*) FROM "TicketTransfers"
UNION ALL SELECT 'Bookings', count(*) FROM "Bookings"
UNION ALL SELECT 'Notifications', count(*) FROM "Notifications";

COMMIT;

-- ---------------------------------------------------------------------
-- 14. KIỂM TRA SAU KHI CHẠY (chạy riêng sau COMMIT)
-- ---------------------------------------------------------------------
-- Thống kê trạng thái chuyển quầy:
-- SELECT "Status", count(*) FROM "TicketTransfers" GROUP BY 1 ORDER BY 1;

-- Mỗi phiếu không quá 1 handling đang mở:
-- SELECT "TicketId", count(*) FROM "TicketHandling"
-- GROUP BY "TicketId" HAVING count(*) FILTER (WHERE "EndedAt" IS NULL) > 1;

-- Phiếu Transferred không được có handling đang mở:
-- SELECT t."Id"
-- FROM "Tickets" t
-- JOIN "TicketHandling" h ON h."TicketId" = t."Id" AND h."EndedAt" IS NULL
-- WHERE t."Status" = 5;

-- Handling có phiên thì mã quầy phải khớp mã quầy của phiên:
-- SELECT h."Id", h."CounterCode", cs."CounterCode"
-- FROM "TicketHandling" h
-- JOIN "CounterSessions" cs ON cs."Id" = h."CounterSessionId"
-- WHERE h."CounterCode" <> cs."CounterCode";
