using DigitalProject.Models;
using System.Linq.Expressions;

namespace DigitalProject.Domain
{
    // 訂單共用的查詢條件：前台「我的訂單」和後台統計要用同一套定義，
    // 改規則只改這裡。Expression 給 EF 翻 SQL，Func 給記憶體 LINQ 用。
    public static class OrderQueries
    {
        // 待超商繳費：Pending + 有一筆未作廢、未繳費的 CVS 付款
        public static readonly Expression<Func<Order, bool>> IsAwaitingCvsPayment = o =>
            o.Status == OrderStatus.Pending &&
            o.Payments.Any(p =>
                p.Provider == PaymentProvider.CVS &&
                p.IsVoid == false &&
                p.Status == PaymentStatus.Pending);

        // 有效訂單：已付款、已完成，或等待超商繳費
        public static readonly Expression<Func<Order, bool>> IsEffective = o =>
            o.Status == OrderStatus.Paid ||
            o.Status == OrderStatus.Completed ||
            (o.Status == OrderStatus.Pending &&
             o.Payments.Any(p =>
                 p.Provider == PaymentProvider.CVS &&
                 p.IsVoid == false &&
                 p.Status == PaymentStatus.Pending));

        // 已入帳（營收）
        public static readonly Expression<Func<Order, bool>> IsRevenue = o =>
            o.Status == OrderStatus.Paid ||
            o.Status == OrderStatus.Completed;

        public static readonly Func<Order, bool> IsEffectiveFunc = IsEffective.Compile();

        public static string ToDisplayName(OrderStatus status) => status switch
        {
            OrderStatus.Pending => "待付款",
            OrderStatus.Paid => "已付款",
            OrderStatus.Completed => "已完成",
            OrderStatus.Cancelled => "已取消",
            _ => "未知"
        };
    }
}
