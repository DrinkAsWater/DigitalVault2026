using DigitalProject.Data;
using DigitalProject.Domain;
using DigitalProject.Interface.Admin;
using DigitalProject.Response;
using Microsoft.EntityFrameworkCore;

namespace DigitalProject.Services.Admin
{
    // 後台統計是跨多張表的唯讀聚合查詢，這裡允許 Service 直接用 DbContext（唯一例外）。
    // Controller 一律不碰 DbContext。
    public class AdminStatsService : IAdminStatsService
    {
        private readonly DigitalVaultStoreDbContext _context;

        public AdminStatsService(DigitalVaultStoreDbContext context)
        {
            _context = context;
        }

        public async Task<AdminStatsResponse> GetStatsAsync()
        {
            var now = DateTime.UtcNow;
            var firstDayOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var totalOrders = await _context.Orders
                .Where(OrderQueries.IsEffective)
                .CountAsync();

            var monthlyRevenue = await _context.Orders
                .Where(o => o.CreatedAt >= firstDayOfMonth)
                .Where(OrderQueries.IsRevenue)
                .SumAsync(o => o.TotalAmount);

            var totalUsers = await _context.Users.CountAsync();

            var pendingOrders = await _context.Orders
                .Where(OrderQueries.IsAwaitingCvsPayment)
                .CountAsync();

            // 先投影原始欄位，狀態名稱在記憶體轉換（EF 翻不了自訂方法）
            var recent = await _context.Orders
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .Select(o => new
                {
                    o.Id,
                    o.OrderNo,
                    UserDisplayName = o.User.DisplayName,
                    o.TotalAmount,
                    o.Status,
                    o.CreatedAt
                })
                .ToListAsync();

            return new AdminStatsResponse
            {
                TotalOrders = totalOrders,
                MonthlyRevenue = monthlyRevenue,
                TotalUsers = totalUsers,
                PendingOrders = pendingOrders,
                RecentOrders = recent.Select(o => new RecentOrderResponse
                {
                    Id = o.Id,
                    OrderNo = o.OrderNo,
                    UserDisplayName = o.UserDisplayName,
                    TotalAmount = o.TotalAmount,
                    StatusName = OrderQueries.ToDisplayName(o.Status),
                    CreatedAt = o.CreatedAt
                }).ToList()
            };
        }
    }
}
