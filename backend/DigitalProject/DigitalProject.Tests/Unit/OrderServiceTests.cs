// Unit/OrderServiceTests.cs
using DigitalProject.Domain;
using DigitalProject.Exceptions;
using DigitalProject.Interface.Orders;
using DigitalProject.Interface.Prouduct;
using DigitalProject.Services;
using FluentAssertions;
using NSubstitute;
using OrderEntity = DigitalProject.Models.Order;
using PaymentEntity = DigitalProject.Models.Payment;

namespace DigitalProject.Tests.Unit
{
    public class OrderServiceTests
    {
        private readonly IOrderRepository _orderRepo = Substitute.For<IOrderRepository>();
        private readonly IProductRepository _productRepo = Substitute.For<IProductRepository>();

        private OrderService CreateSut() => new(_orderRepo, _productRepo);

        private static OrderEntity NewOrder(Guid userId, OrderStatus status = OrderStatus.Pending) => new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            OrderNo = "DV-TEST0001",
            TotalAmount = 100,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

        // ── GetOrderByIdAsync：存在性 + 本人驗證 ─────────────────

        [Fact]
        public async Task GetOrderByIdAsync_Owner_ReturnsOrder()
        {
            var userId = Guid.NewGuid();
            var order = NewOrder(userId);
            _orderRepo.GetByIdAsync(order.Id).Returns(Task.FromResult<OrderEntity?>(order));

            var result = await CreateSut().GetOrderByIdAsync(userId, order.Id);

            result.Id.Should().Be(order.Id);
        }

        [Fact]
        public async Task GetOrderByIdAsync_NotOwner_Throws403()
        {
            var order = NewOrder(Guid.NewGuid());
            _orderRepo.GetByIdAsync(order.Id).Returns(Task.FromResult<OrderEntity?>(order));

            var act = () => CreateSut().GetOrderByIdAsync(Guid.NewGuid(), order.Id);

            (await act.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(403);
        }

        [Fact]
        public async Task GetOrderByIdAsync_NotFound_Throws404()
        {
            _orderRepo.GetByIdAsync(Arg.Any<Guid>()).Returns(Task.FromResult<OrderEntity?>(null));

            var act = () => CreateSut().GetOrderByIdAsync(Guid.NewGuid(), Guid.NewGuid());

            (await act.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(404);
        }

        // ── CancelOrderAsync ───────────────────────────────────

        [Fact]
        public async Task CancelOrderAsync_PaidOrder_Throws400_AndDoesNotUpdate()
        {
            var userId = Guid.NewGuid();
            var order = NewOrder(userId, OrderStatus.Paid);
            _orderRepo.GetByIdAsync(order.Id).Returns(Task.FromResult<OrderEntity?>(order));

            var act = () => CreateSut().CancelOrderAsync(userId, order.Id);

            (await act.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(400);
            await _orderRepo.DidNotReceive().UpdateStatusAsync(Arg.Any<Guid>(), Arg.Any<OrderStatus>());
        }

        // ── OrderQueries.IsEffective（前台列表 / 後台統計共用規則）──

        [Theory]
        [InlineData(OrderStatus.Paid, true)]
        [InlineData(OrderStatus.Completed, true)]
        [InlineData(OrderStatus.Cancelled, false)]
        [InlineData(OrderStatus.Pending, false)]   // 沒有待繳的超商付款
        public void IsEffective_ByStatus(OrderStatus status, bool expected)
        {
            var order = NewOrder(Guid.NewGuid(), status);

            OrderQueries.IsEffectiveFunc(order).Should().Be(expected);
        }

        [Fact]
        public void IsEffective_PendingWithOpenCvsPayment_IsTrue()
        {
            var order = NewOrder(Guid.NewGuid(), OrderStatus.Pending);
            order.Payments.Add(new PaymentEntity
            {
                Provider = PaymentProvider.CVS,
                Status = PaymentStatus.Pending,
                IsVoid = false
            });

            OrderQueries.IsEffectiveFunc(order).Should().BeTrue();
        }
    }
}
