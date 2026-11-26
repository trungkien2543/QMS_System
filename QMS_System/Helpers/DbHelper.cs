using Microsoft.EntityFrameworkCore;
using Npgsql;
using QMS_System.Constants;
using QMS_System.Exceptions;

namespace QMS_System.Helpers
{
    public static class DbHelper
    {
        // Lưu DB, bắt DbUpdateException và đổi lỗi của Postgres thành exception của project.
        // Dùng thay cho SaveChangesAsync() ở mọi service.
        public static async Task SaveChangesSafeAsync(this DbContext context)
        {
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg)
            {
                switch (pg.SqlState)
                {
                    case PostgresErrorCodes.UniqueViolation:
                        throw new ConflictException(Lookup(DbConstraints.Unique, pg.ConstraintName, DbConstraints.DefaultUniqueMessage));

                    case PostgresErrorCodes.ForeignKeyViolation:
                        throw new ConflictException(Lookup(DbConstraints.ForeignKey, pg.ConstraintName, DbConstraints.DefaultForeignKeyMessage));

                    case PostgresErrorCodes.NotNullViolation:
                    case PostgresErrorCodes.StringDataRightTruncation:
                        throw new BadRequestException(DbConstraints.InvalidDataMessage);

                    default:
                        throw; // lỗi khác: để GlobalExceptionHandler ghi log và trả 500
                }
            }
        }

        private static string Lookup(IReadOnlyDictionary<string, string> map, string? constraintName, string fallback)
            => constraintName != null && map.TryGetValue(constraintName, out var message) ? message : fallback;
    }
}
