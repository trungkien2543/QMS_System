namespace QMS_System.Constants
{
    // Quản lý tập trung tên constraint của DB và thông báo lỗi tương ứng.
    // Thêm unique index / khóa ngoại mới ở MyDBContext: thêm 1 dòng vào dictionary tương ứng.
    // Tên constraint phải khớp với tên trong DB (xem ConstraintName trong log lỗi của Postgres).
    // Tên mặc định của EF: unique index = IX_{Bảng}_{Cột}, khóa chính = PK_{Bảng}, khóa ngoại = FK_{BảngCon}_{BảngCha}_{Cột}.
    public static class DbConstraints
    {
        public const string DefaultUniqueMessage = "Dữ liệu bị trùng với bản ghi đã có";
        public const string DefaultForeignKeyMessage = "Dữ liệu đang liên kết với dữ liệu khác, không thể thực hiện thao tác";
        public const string InvalidDataMessage = "Dữ liệu không hợp lệ";

        // Vi phạm unique (23505): khóa chính hoặc unique index
        public static readonly IReadOnlyDictionary<string, string> Unique = new Dictionary<string, string>
        {
            // Unit
            ["PK_Units"] = "Mã đơn vị đã tồn tại",
            ["IX_Units_Email"] = "Email đã được sử dụng bởi đơn vị khác",
            ["IX_Units_Phone"] = "Số điện thoại đã được sử dụng bởi đơn vị khác",

            // Account
            ["IX_Accounts_UserName"] = "Tên đăng nhập đã tồn tại",
            ["IX_Accounts_Email"] = "Email đã tồn tại",
            ["IX_Accounts_Phone"] = "Số điện thoại đã tồn tại",

            // Role
            ["IX_Roles_Name"] = "Tên vai trò đã tồn tại",

            // Service, Counter, Device
            ["PK_Services"] = "Mã dịch vụ đã tồn tại",
            ["PK_Counters"] = "Mã quầy đã tồn tại",
            ["PK_Devices"] = "Mã thiết bị đã tồn tại",

            // Counter session
            ["IX_CounterSessions_CounterCode"] = "Quầy đang có phiên làm việc chưa kết thúc",
            ["IX_CounterSessions_AccountId"] = "Tài khoản đang có phiên làm việc chưa kết thúc",

            // Customer, Booking, Ticket
            ["IX_Customers_CCCD"] = "CCCD đã tồn tại",
            ["IX_Customers_Email"] = "Email đã tồn tại",
            ["IX_Bookings_QrCode"] = "Mã QR đã tồn tại",
            ["IX_Tickets_BookingId"] = "Lịch hẹn này đã có phiếu",
            ["IX_TicketHandling_TicketId"] = "Phiếu đang được xử lý",
            ["IX_TicketFeedbacks_TicketHandlingId"] = "Lượt xử lý này đã được đánh giá",
        };

        // Vi phạm khóa ngoại (23503): còn dữ liệu liên quan khi xóa
        public static readonly IReadOnlyDictionary<string, string> ForeignKey = new Dictionary<string, string>
        {
            // Unit
            ["FK_Accounts_Units_UnitCode"] = "Đơn vị đang có tài khoản, không thể xóa",
            ["FK_Services_Units_UnitCode"] = "Đơn vị đang có dịch vụ, không thể xóa",
            ["FK_Devices_Units_UnitCode"] = "Đơn vị đang có thiết bị, không thể xóa",
            ["FK_Counters_Units_UnitCode"] = "Đơn vị đang có quầy, không thể xóa",
            ["FK_News_Units_UnitCode"] = "Đơn vị đang có tin tức, không thể xóa",

            // Role
            ["FK_Accounts_Roles_RoleId"] = "Vai trò đang được gán cho tài khoản, không thể xóa",

            // Account
            ["FK_News_Accounts_PostedByAccountId"] = "Tài khoản đã đăng tin tức, không thể xóa",
            ["FK_CounterSessions_Accounts_AccountId"] = "Tài khoản đã có lịch sử làm việc tại quầy, không thể xóa",
        };
    }
}
