-- =====================================================================
-- TRUY VẤN LẤY ID THỰC TẾ CHO POSTMAN COLLECTION v2
-- Chạy SAU QMS_System_Seed_ChuyenQuay.sql.
-- Không giả định Ticket.Id / TicketTransfer.Id bắt đầu từ 1 hay 1001.
-- Các enum theo seed hiện tại: Ticket InProgress=1, Completed=2;
-- TicketHandling Assigned=0, Called=1, Serving=2;
-- TicketTransfer Pending=0, Accepted=1, Rejected=2, AutoAccepted=3.
-- =====================================================================

-- 1. Ticket đang xử lý + handling mở + quầy nhận đang Active/Processing
--    Dùng một dòng để điền ticketIdSend1, sourceCounterCode, targetCounterCode.
SELECT
    t."Id" AS "ticketIdSend1",
    h."CounterCode" AS "sourceCounterCode",
    t."ServiceCode",
    target."Code" AS "targetCounterCode",
    a."UserName" AS "loginAccount",
    h."CounterSessionId"
FROM "Tickets" t
JOIN "TicketHandling" h ON h."TicketId" = t."Id"
JOIN "CounterSessions" s ON s."Id" = h."CounterSessionId" AND s."EndedAt" IS NULL
JOIN "Accounts" a ON a."Id" = s."AccountId"
JOIN "Counters" source ON source."Code" = h."CounterCode"
JOIN "CounterService" cs ON cs."ServicesCode" = t."ServiceCode"
JOIN "Counters" target ON target."Code" = cs."CountersCode"
WHERE t."Status" = 1
  AND h."Status" IN (0, 1, 2)
  AND h."EndedAt" IS NULL
  AND target."Code" <> source."Code"
  AND target."UnitCode" = source."UnitCode"
  AND target."Status" = 1
  AND target."OperatingStatus" = 1
ORDER BY h."CounterCode", t."Id"
LIMIT 20;

-- 2. Kiểm tra có đủ 2 ticket cùng quầy gửi để chạy TC02 hay không.
--    Seed hiện tại thường chỉ tạo 1 handling mở ở Q01 và 1 ở Q05,
--    nên TC02 có thể không có dữ liệu phù hợp. Không tự lấy 2 ticket khác quầy.
SELECT
    h."CounterCode" AS "sourceCounterCode",
    cs."CountersCode" AS "targetCounterCode",
    t."ServiceCode",
    array_agg(t."Id" ORDER BY t."Id") AS "ticketIds",
    count(*) AS "ticketCount"
FROM "Tickets" t
JOIN "TicketHandling" h ON h."TicketId" = t."Id"
JOIN "CounterSessions" s ON s."Id" = h."CounterSessionId" AND s."EndedAt" IS NULL
JOIN "CounterService" cs ON cs."ServicesCode" = t."ServiceCode"
JOIN "Counters" target ON target."Code" = cs."CountersCode"
WHERE t."Status" = 1
  AND h."Status" IN (0, 1, 2)
  AND h."EndedAt" IS NULL
  AND target."Code" <> h."CounterCode"
  AND target."Status" = 1
  AND target."OperatingStatus" = 1
GROUP BY h."CounterCode", cs."CountersCode", t."ServiceCode"
HAVING count(*) >= 2
ORDER BY h."CounterCode";

-- 3. Ticket đang xử lý ở quầy khác (điền otherCounterTicketId).
SELECT t."Id" AS "otherCounterTicketId", h."CounterCode", t."ServiceCode", a."UserName" AS "loginAccount"
FROM "Tickets" t
JOIN "TicketHandling" h ON h."TicketId" = t."Id"
JOIN "CounterSessions" s ON s."Id" = h."CounterSessionId" AND s."EndedAt" IS NULL
JOIN "Accounts" a ON a."Id" = s."AccountId"
WHERE t."Status" = 1 AND h."Status" IN (0, 1, 2) AND h."EndedAt" IS NULL
ORDER BY t."Id";

-- 4. Ticket Completed (điền completedTicketId).
SELECT t."Id" AS "completedTicketId", t."ServiceCode", t."CompletedAt"
FROM "Tickets" t
WHERE t."Status" = 2
ORDER BY t."Id" DESC
LIMIT 20;

-- 5. Ticket đang xử lý nhưng target counter KHÔNG phục vụ service (điền 2 biến TC10).
--    Chọn target cùng đơn vị, Active/Processing và không có liên kết CounterService.
SELECT t."Id" AS "unsupportedServiceTicketId",
       h."CounterCode" AS "sourceCounterCode",
       t."ServiceCode",
       target."Code" AS "unsupportedTargetCounterCode",
       a."UserName" AS "loginAccount"
FROM "Tickets" t
JOIN "TicketHandling" h ON h."TicketId" = t."Id"
JOIN "CounterSessions" s ON s."Id" = h."CounterSessionId" AND s."EndedAt" IS NULL
JOIN "Accounts" a ON a."Id" = s."AccountId"
JOIN "Counters" source ON source."Code" = h."CounterCode"
JOIN "Counters" target ON target."UnitCode" = source."UnitCode"
WHERE t."Status" = 1
  AND h."Status" IN (0, 1, 2)
  AND h."EndedAt" IS NULL
  AND target."Code" <> source."Code"
  AND target."Status" = 1
  AND target."OperatingStatus" = 1
  AND NOT EXISTS (
      SELECT 1 FROM "CounterService" cs
      WHERE cs."CountersCode" = target."Code"
        AND cs."ServicesCode" = t."ServiceCode"
  )
ORDER BY t."Id", target."Code"
LIMIT 20;

-- 6. Các yêu cầu chuyển Pending đang chờ ở từng quầy nhận.
--    Dùng ID trả về để điền pendingTransferId1..3 / rejectTransferId1..6.
SELECT tr."Id" AS "transferId",
       tr."TicketId",
       tr."FromCounterCode",
       tr."ToCounterCode",
       tr."Status",
       tr."RequestedAt",
       tr."ExpiresAt",
       a."UserName" AS "requestedBy"
FROM "TicketTransfers" tr
LEFT JOIN "Accounts" a ON a."Id" = tr."RequestedByAccountId"
WHERE tr."Status" = 0
ORDER BY tr."ToCounterCode", tr."Id";

-- 7. Yêu cầu đã AutoAccepted (điền autoAcceptedTransferId).
SELECT tr."Id" AS "autoAcceptedTransferId",
       tr."TicketId", tr."FromCounterCode", tr."ToCounterCode",
       tr."Status", tr."RequestedAt", tr."ExpiresAt", tr."RespondedAt"
FROM "TicketTransfers" tr
WHERE tr."Status" = 3
ORDER BY tr."Id" DESC;

-- 8. Yêu cầu Pending gửi tới quầy khác với quầy đang đăng nhập (negative authorization test).
--    Chọn một ID và đăng nhập bằng tài khoản thuộc quầy KHÔNG phải ToCounterCode.
SELECT tr."Id" AS "transferToOtherCounterId",
       tr."FromCounterCode", tr."ToCounterCode", tr."Status"
FROM "TicketTransfers" tr
WHERE tr."Status" = 0
ORDER BY tr."Id";

-- 9. Xác nhận trạng thái quầy theo seed hiện tại.
SELECT "Code", "Status", "OperatingStatus"
FROM "Counters"
WHERE "Code" IN ('HCM-Q01','HCM-Q02','HCM-Q03','HCM-Q04','HCM-Q05','HCM-Q06','HCM-Q07','HCM-Q08','HCM-Q12','HCM-Q14','HCM-Q15')
ORDER BY "Code";

-- 10. Xem phiên đang mở + tài khoản cần đăng nhập cho từng quầy.
SELECT s."CounterCode", a."UserName", s."StartedAt", s."EndedAt"
FROM "CounterSessions" s
JOIN "Accounts" a ON a."Id" = s."AccountId"
WHERE s."EndedAt" IS NULL
  AND s."CounterCode" LIKE 'HCM-Q%'
ORDER BY s."CounterCode";
