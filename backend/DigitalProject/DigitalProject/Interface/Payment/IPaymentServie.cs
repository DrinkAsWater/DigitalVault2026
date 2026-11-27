using DigitalProject.Request;
using DigitalProject.Response;

namespace DigitalProject.Interface.Payment
{
    public interface IPaymentServie
    {
        Task<PaymentResponse> PayAsync(Guid userId, PaymentRequest request);
        Task<List<PaymentResponse>> GetByOrderIdAsync(Guid userId, Guid orderId);      // 404 / 403 由 Service 丟
        Task<PaymentResponse> ConfirmCVSPaymentAsync(Guid userId, Guid paymentId);    // 只能確認自己的付款
        Task<PaymentResponse> VoidAsync(Guid adminUserId, Guid paymentId, string reason);
        Task<PagedResponse<PaymentResponse>> GetAllAsync(PagedRequest request);
        Task<CheckoutResponse> CheckoutAsync(Guid userId, CheckoutRequest request);
    }
}
