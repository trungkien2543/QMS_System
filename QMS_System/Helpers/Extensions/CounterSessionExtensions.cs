using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Models;

namespace QMS_System.Helpers.Extensions
{
    public static class CounterSessionExtensions
    {
        // Phiên làm việc đang mở của tài khoản; không có thì trả 400 qua GlobalExceptionHandler
        public static async Task<CounterSession> GetOpenSessionAsync(this MyDBContext db, int accountId)
        {
            return await db.CounterSessions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.AccountId == accountId && s.EndedAt == null)
                ?? throw new BadRequestException("Bạn chưa mở phiên làm việc tại quầy nào");
        }

        // Quầy của phiên làm việc đang mở, có theo dõi để sửa trạng thái
        public static async Task<Counter> GetWorkingCounterAsync(this MyDBContext db, int accountId)
        {
            return await db.Counters
                .FirstOrDefaultAsync(c => c.Sessions.Any(s => s.AccountId == accountId && s.EndedAt == null))
                ?? throw new BadRequestException("Bạn chưa mở phiên làm việc tại quầy nào");
        }
    }
}
