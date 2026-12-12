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