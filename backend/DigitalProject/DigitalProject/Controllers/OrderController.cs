using DigitalProject.Interface.Orders;
using DigitalProject.Request;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigitalProject.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrderController : BaseController
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        // POST api/order
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
        {
            var order = await _orderService.CreateOrderAsync(CurrentUserId, request);
            return Ok(order);
        }

        // GET api/order/my
        [HttpGet("my")]
        public async Task<IActionResult> GetMyOrders()
        {
            var orders = await _orderService.GetUserOrdersAsync(CurrentUserId);
            return Ok(orders);
        }

        // GET api/order/{id}
        // 存在性與本人驗證都在 Service（404 / 403）
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var order = await _orderService.GetOrderByIdAsync(CurrentUserId, id);
            return Ok(order);
        }

        // PUT api/order/{id}/cancel
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> Cancel(Guid id)
        {
            await _orderService.CancelOrderAsync(CurrentUserId, id);
            return Ok(new { message = "訂單已取消" });
        }

        // GET /api/order/{orderId}/download
        [HttpGet("{orderId}/download")]
        public async Task<IActionResult> GetDownload(Guid orderId)
        {
            var result = await _orderService.GetDownloadAsync(CurrentUserId, orderId);
            return Ok(result);
        }

        // GET api/order
        // 分頁查詢（保留為根 GET，避免與其它無路徑的 GET 衝突）
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] PagedRequest request)
        {
            var result = await _orderService.GetUserOrdersAsync(CurrentUserId, request);
            return Ok(result);
        }
    }
}
