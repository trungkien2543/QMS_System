BEGIN;

CREATE TEMP TABLE _dev AS
SELECT "Code", "UnitCode", "Type", right("Code", 2)::int AS g
FROM "Devices" WHERE "Code" ~ '^(HN|HCM)-DEV[0-9]{2}$';

-- 1. Xóa liên kết sai loại
DELETE FROM "DeviceCounter" WHERE "DevicesCode" IN (SELECT "Code" FROM _dev WHERE "Type" IN (1, 2, 3));
DELETE FROM "DeviceService" WHERE "DevicesCode" IN (SELECT "Code" FROM _dev WHERE "Type" IN (0, 1));

-- 2. Màn hình quầy: đúng 1 quầy, mỗi màn hình một quầy riêng
INSERT INTO "DeviceCounter"("CountersCode","DevicesCode")
SELECT c."Code", d."Code"
FROM (SELECT "Code", "UnitCode",
             row_number() OVER (PARTITION BY "UnitCode" ORDER BY "Code") AS k
      FROM _dev WHERE "Type" = 1) d
JOIN (SELECT "Code", "UnitCode",
             row_number() OVER (PARTITION BY "UnitCode" ORDER BY "Code") AS k,
             count(*) OVER (PARTITION BY "UnitCode") AS total
      FROM "Counters") c
  ON c."UnitCode" = d."UnitCode" AND c.k = ((d.k - 1) % c.total) + 1
ON CONFLICT DO NOTHING;

-- 3. Màn hình trung tâm đang có 3 quầy (hợp lệ), kiosk và thiết bị đánh giá đang có 8 dịch vụ (hợp lệ): giữ nguyên

-- 4. ShowQueue, IP, âm lượng, heartbeat
UPDATE "Devices" d
SET "ShowQueue" = CASE WHEN x."Type" IN (0, 1) THEN (x.g % 3 <> 0) END,
    "IpAddress" = CASE WHEN x.g % 5 = 0 THEN NULL
                       ELSE '192.168.' || (10 + CASE WHEN x."UnitCode" ILIKE 'tt-hn' THEN 1 ELSE 2 END) || '.' || (10 + x.g) END,
    "Volume" = 30 + (x.g * 10) % 61,
    "LastHeartbeatAt" = CASE WHEN x.g % 7 = 0 THEN now() - interval '1 day'
                             WHEN x.g % 5 = 0 THEN NULL
                             WHEN x.g % 4 = 0 THEN now() - (5 + random() * 25) * interval '1 minute'
                             ELSE now() - random() * interval '30 seconds' END
FROM _dev x
WHERE d."Code" = x."Code";

COMMIT;