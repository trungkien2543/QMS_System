-- =====================================================================
-- SEED DỮ LIỆU LỚN CHO qms_system (PostgreSQL)
-- Đơn vị dùng để seed: TT-HN (tiền tố HN) và TT-HCM (tiền tố HCM)
-- Chạy 1 lần duy nhất. Toàn bộ nằm trong 1 transaction: lỗi thì rollback hết.
--
-- Mật khẩu của mọi tài khoản/khách hàng seed = mật khẩu của tài khoản 'admin'
-- (copy PasswordHash từ admin nên không cần biết thuật toán hash).
--
-- QUAN TRỌNG: giá trị các enum Status/Type/Channel ở mục 0 bên dưới là GIẢ ĐỊNH
-- (chỉ chắc chắn: Unit/Account/Service Active = 1, Inactive = 0,
--  CounterAssignmentMode 0/1, Device.Type thuộc 0..3).
-- Hãy đối chiếu với enum trong code và sửa lại cho đúng trước khi chạy.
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
  ('n_staff_per_unit', 15),         -- phải <= n_counters_per_unit (nhân viên n làm ở quầy n)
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
  ('open_sessions_per_unit', 8),    -- số quầy đang mở hôm nay mỗi đơn vị
  ('feedback_percent', 40),
  -- Enum (GIẢ ĐỊNH - sửa theo code của bạn)
  ('counter_active', 1),
  ('device_active', 1), ('device_inactive', 0),
  ('customer_active', 1), ('customer_locked', 0),
  ('news_draft', 0), ('news_published', 1), ('news_hidden', 2),
  ('booking_booked', 0), ('booking_checked_in', 1), ('booking_cancelled', 2), ('booking_expired', 3),
  ('ticket_waiting', 0), ('ticket_serving', 1), ('ticket_completed', 2), ('ticket_cancelled', 3),
  ('handling_called', 0), ('handling_processing', 1), ('handling_completed', 2), ('handling_no_show', 3),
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

-- Chặn chạy trùng
DO $$
BEGIN
  IF EXISTS (SELECT 1 FROM "Services" WHERE "Code" LIKE 'HN-DV%' OR "Code" LIKE 'HCM-DV%') THEN
    RAISE EXCEPTION 'Dữ liệu seed đã tồn tại. Xóa dữ liệu seed cũ trước khi chạy lại.';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM "Accounts" WHERE "UserName" = 'admin') THEN
    RAISE EXCEPTION 'Không tìm thấy tài khoản admin để lấy PasswordHash.';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM "Units" WHERE "Code" IN ('TT-HN', 'TT-HCM')) THEN
    RAISE EXCEPTION 'Thiếu đơn vị TT-HN / TT-HCM.';
  END IF;
END $$;

CREATE TEMP TABLE _pw AS SELECT "PasswordHash" AS h FROM "Accounts" WHERE "UserName" = 'admin';

CREATE TEMP TABLE _units (idx int, code text, prefix text);
INSERT INTO _units VALUES (1, 'TT-HN', 'HN'), (2, 'TT-HCM', 'HCM');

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
       (random() < 0.3)::int,                       -- CounterAssignmentMode 0/1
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
-- 2. QUẦY + liên kết quầy-dịch vụ
-- ---------------------------------------------------------------------
INSERT INTO "Counters"("Code","UnitCode","Name","Description","Status")
SELECT u.prefix || '-Q' || lpad(g::text, 2, '0'),
       u.code,
       'Quầy ' || lpad(g::text, 2, '0'),
       'Quầy giao dịch số ' || g || ' - ' || u.code,
       pg_temp.cfg('counter_active')::int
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
-- ---------------------------------------------------------------------
INSERT INTO "Devices"("Code","UnitCode","Name","Type","Status","LastHeartbeatAt","CreatedAt")
SELECT u.prefix || '-DEV' || lpad(g::text, 2, '0'),
       u.code,
       'Thiết bị ' || lpad(g::text, 2, '0') || ' - ' || u.prefix,
       (g - 1) % 4,                                                  -- Type 0..3
       CASE WHEN g % 7 = 0 THEN pg_temp.cfg('device_inactive')::int ELSE pg_temp.cfg('device_active')::int END,
       now() - random() * interval '30 minutes',
       now() - (30 + random() * 150) * interval '1 day'
FROM _units u CROSS JOIN generate_series(1, pg_temp.cfg('n_devices_per_unit')::int) g;

INSERT INTO "DeviceCounter"("CountersCode","DevicesCode")
SELECT x."Code", d."Code"
FROM "Devices" d
CROSS JOIN LATERAL (
  SELECT c."Code" FROM "Counters" c WHERE c."UnitCode" = d."UnitCode" ORDER BY random() LIMIT 3
) x
WHERE d."UnitCode" IN (SELECT code FROM _units)
ON CONFLICT DO NOTHING;

INSERT INTO "DeviceService"("DevicesCode","ServicesCode")
SELECT d."Code", x.code
FROM "Devices" d
CROSS JOIN LATERAL (
  SELECT sv.code FROM _svc sv WHERE sv.unit_code = d."UnitCode" ORDER BY random() LIMIT 8
) x
WHERE d."UnitCode" IN (SELECT code FROM _units)
ON CONFLICT DO NOTHING;

-- ---------------------------------------------------------------------
-- 4. TÀI KHOẢN (quản trị + nhân viên)
--    Username: hn.ql01, hn.nv01 ... | nhân viên nv<N> làm ở quầy Q<N>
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

-- Nhân viên <-> quầy (1-1)
CREATE TEMP TABLE _staff AS
SELECT a."Id" AS account_id,
       a."UnitCode" AS unit_code,
       right(a."UserName", 2)::int AS n,
       u.prefix || '-Q' || right(a."UserName", 2) AS counter_code
FROM "Accounts" a
JOIN _units u ON u.code = a."UnitCode"
WHERE a."UserName" LIKE lower(u.prefix) || '.nv%';

-- ---------------------------------------------------------------------
-- 5. TIN TỨC
-- ---------------------------------------------------------------------
INSERT INTO "News"("Title","Content","Status","CreatedAt","PublishedAt","Attachments","UnitCode","PostedByAccountId")
SELECT x.title, x.content, x.status, x.created,
       CASE WHEN x.status = pg_temp.cfg('news_published')::int THEN x.created + interval '1 hour' END,
       '{}'::bytea[],
       x.code,
       (SELECT a."Id" FROM "Accounts" a
         WHERE a."UnitCode" = x.code AND a."UserName" LIKE '%.ql%' AND x.g > 0
         ORDER BY random() LIMIT 1)
FROM (
  SELECT u.code, g,
         pg_temp.pick(ARRAY['Thông báo lịch làm việc','Hướng dẫn thủ tục','Thông báo bảo trì hệ thống','Điều chỉnh giờ tiếp nhận hồ sơ','Công khai quy trình giải quyết'])
           || ' số ' || g || '/' || u.prefix AS title,
         'Nội dung thông báo số ' || g || ' của ' || u.code || '. Người dân vui lòng theo dõi để thực hiện thủ tục thuận lợi, đúng quy định.' AS content,
         CASE WHEN r < 0.70 THEN pg_temp.cfg('news_published')::int
              WHEN r < 0.85 THEN pg_temp.cfg('news_draft')::int
              ELSE pg_temp.cfg('news_hidden')::int END AS status,
         now() - random() * interval '90 days' AS created
  FROM _units u
  CROSS JOIN generate_series(1, pg_temp.cfg('n_news_per_unit')::int) g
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
--    7a. Lịch sử: mỗi ngày làm việc 2 ca (sáng/chiều), đã kết thúc
--    7b. Hôm nay: một số quầy đang mở (EndedAt IS NULL)
-- ---------------------------------------------------------------------
INSERT INTO _cfg(k, v) SELECT 'session_base', COALESCE(max("Id"), 0) FROM "CounterSessions";

INSERT INTO "CounterSessions"("StartedAt","EndedAt","AccountId","CounterCode")
SELECT pg_temp.local_ts(d::date, sh.st) + random() * interval '10 minutes',
       pg_temp.local_ts(d::date, sh.en) + random() * interval '10 minutes',
       st.account_id,
       st.counter_code
FROM _staff st
CROSS JOIN generate_series(current_date - pg_temp.cfg('history_days')::int, current_date - 1, interval '1 day') d
CROSS JOIN (VALUES (time '07:30', time '11:30'), (time '13:00', time '17:00')) AS sh(st, en)
WHERE extract(isodow FROM d) < 6        -- thứ 2..thứ 6
  AND random() > 0.05;                  -- ~5% ca nghỉ

INSERT INTO "CounterSessions"("StartedAt","EndedAt","AccountId","CounterCode")
SELECT now() - (1 + random() * 3) * interval '1 hour', NULL, st.account_id, st.counter_code
FROM _staff st
WHERE st.n <= pg_temp.cfg('open_sessions_per_unit');

-- ---------------------------------------------------------------------
-- 8. PHIẾU + XỬ LÝ + ĐÁNH GIÁ cho các phiên đã kết thúc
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

INSERT INTO "Tickets"("Id","Number","Status","ReasonCancelled","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT pg_temp.cfg('ticket_base') + n,
       '',
       CASE WHEN no_show THEN pg_temp.cfg('ticket_cancelled')::int ELSE pg_temp.cfg('ticket_completed')::int END,
       CASE WHEN no_show THEN 'Khách vắng mặt khi được gọi' END,
       issued_at,
       CASE WHEN no_show THEN last_called_at + interval '1 minute' ELSE ended_at END,
       service_code,
       NULL
FROM _tl3;

INSERT INTO "TicketHandling"("Id","Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_base') + n,
       CASE WHEN no_show THEN pg_temp.cfg('handling_no_show')::int ELSE pg_temp.cfg('handling_completed')::int END,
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
-- 9. PHIẾU HỦY (không qua quầy), PHIẾU ĐANG CHỜ, PHIẾU ĐANG PHỤC VỤ
-- ---------------------------------------------------------------------
-- 9a. Phiếu bị hủy ~3% tổng số phiếu đã xử lý
INSERT INTO "Tickets"("Number","Status","ReasonCancelled","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT '',
       pg_temp.cfg('ticket_cancelled')::int,
       pg_temp.pick(ARRAY['Khách hàng hủy phiếu','Hồ sơ chưa đủ điều kiện','Khách rời đi trước khi được gọi','Hết giờ làm việc']),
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

-- 9b. Phiếu đang chờ hôm nay (4 phiếu / dịch vụ Active)
INSERT INTO "Tickets"("Number","Status","ReasonCancelled","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT '', pg_temp.cfg('ticket_waiting')::int, NULL,
       now() - (1 + random() * 90) * interval '1 minute', NULL, sv.code, NULL
FROM _svc sv CROSS JOIN generate_series(1, 4);

-- 9c. Phiếu đang phục vụ ở các quầy đang mở
CREATE TEMP TABLE _open AS
SELECT row_number() OVER (ORDER BY s."Id") AS n, s."Id" AS session_id, s."CounterCode" AS counter_code,
       (SELECT cs."ServicesCode" FROM "CounterService" cs
         WHERE cs."CountersCode" = s."CounterCode" ORDER BY random() LIMIT 1) AS service_code
FROM "CounterSessions" s
WHERE s."EndedAt" IS NULL AND s."Id" > pg_temp.cfg('session_base');

INSERT INTO _cfg(k, v) SELECT 'ticket_base2', max("Id") FROM "Tickets";
INSERT INTO _cfg(k, v) SELECT 'handling_base2', max("Id") FROM "TicketHandling";

INSERT INTO "Tickets"("Id","Number","Status","ReasonCancelled","IssuedAt","CompletedAt","ServiceCode","BookingId")
SELECT pg_temp.cfg('ticket_base2') + n, '', pg_temp.cfg('ticket_serving')::int, NULL,
       now() - interval '20 minutes', NULL, service_code, NULL
FROM _open;

INSERT INTO "TicketHandling"("Id","Status","CallCount","CalledAt","LastCalledAt","StartedAt","EndedAt","TicketId","CounterCode","CounterSessionId","TransferredFromHandlingId")
SELECT pg_temp.cfg('handling_base2') + n, pg_temp.cfg('handling_processing')::int, 1,
       now() - interval '8 minutes', now() - interval '8 minutes', now() - interval '6 minutes', NULL,
       pg_temp.cfg('ticket_base2') + n, counter_code, session_id, NULL
FROM _open;

SELECT setval(pg_get_serial_sequence('public."Tickets"', 'Id'), (SELECT max("Id") FROM "Tickets"));
SELECT setval(pg_get_serial_sequence('public."TicketHandling"', 'Id'), (SELECT max("Id") FROM "TicketHandling"));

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
-- 11. ĐÁNH SỐ PHIẾU: <mã dịch vụ ngắn>-<số thứ tự trong ngày>, ví dụ DV01-007
-- ---------------------------------------------------------------------
UPDATE "Tickets" t
SET "Number" = substr(n."ServiceCode", position('-' IN n."ServiceCode") + 1) || '-' || lpad(n.rn::text, 3, '0')
FROM (
  SELECT "Id", "ServiceCode",
         row_number() OVER (PARTITION BY "ServiceCode", ("IssuedAt" AT TIME ZONE 'Asia/Ho_Chi_Minh')::date
                            ORDER BY "IssuedAt", "Id") AS rn
  FROM "Tickets"
) n
WHERE t."Id" = n."Id" AND t."Number" = '';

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
UNION ALL SELECT 'Counters', count(*) FROM "Counters"
UNION ALL SELECT 'CounterService', count(*) FROM "CounterService"
UNION ALL SELECT 'Devices', count(*) FROM "Devices"
UNION ALL SELECT 'Accounts', count(*) FROM "Accounts"
UNION ALL SELECT 'News', count(*) FROM "News"
UNION ALL SELECT 'Customers', count(*) FROM "Customers"
UNION ALL SELECT 'CounterSessions', count(*) FROM "CounterSessions"
UNION ALL SELECT 'Tickets', count(*) FROM "Tickets"
UNION ALL SELECT 'TicketHandling', count(*) FROM "TicketHandling"
UNION ALL SELECT 'TicketFeedbacks', count(*) FROM "TicketFeedbacks"
UNION ALL SELECT 'Bookings', count(*) FROM "Bookings"
UNION ALL SELECT 'Notifications', count(*) FROM "Notifications";

COMMIT;
