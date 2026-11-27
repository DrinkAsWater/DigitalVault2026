using DigitalProject.Interface.Payment;
using DigitalProject.Request;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigitalProject.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PaymentController : BaseController
    {
        private readonly IPaymentServie _paymentService;

        public PaymentController(IPaymentServie paymentService)
        {
            _paymentService = paymentService;
        }

        // POST /api/payment
        // 信用卡或超商付款（舊入口）
        [HttpPost]
        public async Task<IActionResult> Pay([FromBody] PaymentRequest request)
        {
            var result = await _paymentService.PayAsync(CurrentUserId, request);
            return Ok(result);
        }

        // GET /api/payment/order/{orderId}
        // 取得訂單所有付款紀錄（只能看自己的訂單）
        [HttpGet("order/{orderId}")]
        public async Task<IActionResult> GetByOrder(Guid orderId)
        {
            var payments = await _paymentService.GetByOrderIdAsync(CurrentUserId, orderId);
            return Ok(payments);
        }

        // PUT /api/payment/{id}/cvs-confirm
        // 模擬超商繳費完成（只能確認自己的付款）
        [HttpPut("{id}/cvs-confirm")]
        public async Task<IActionResult> ConfirmCVS(Guid id)
        {
            var result = await _paymentService.ConfirmCVSPaymentAsync(CurrentUserId, id);
            return Ok(result);
        }

        // POST /api/payment/checkout
        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request)
        {
            var result = await _paymentService.CheckoutAsync(CurrentUserId, request);
            return Ok(result);
        }
    }
}
