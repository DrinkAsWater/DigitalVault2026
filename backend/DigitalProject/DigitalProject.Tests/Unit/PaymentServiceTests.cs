// Unit/PaymentServiceTests.cs
using DigitalProject.Domain;
using DigitalProject.Exceptions;
using DigitalProject.Hubs;
using DigitalProject.Interface.Orders;
using DigitalProject.Interface.Payment;
using DigitalProject.Interface.Prouduct;
using DigitalProject.Services.Payment;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;
using OrderEntity = DigitalProject.Models.Order;
using PaymentEntity = DigitalProject.Models.Payment;

namespace DigitalProject.Tests.Unit
{
    public class PaymentServiceTests
    {
        private readonly IPaymentRepository _paymentRepo = Substitute.For<IPaymentRepository>();
        private readonly IOrderRepository _orderRepo = Substitute.For<IOrderRepository>();
        private readonly IProductRepository _productRepo = Substitute.For<IProductRepository>();
        private readonly IHubContext<AdminNotificationHub> _hub = Substitute.For<IHubContext<AdminNotificationHub>>();

        private PaymentService CreateSut() => new(_paymentRepo, _orderRepo, _productRepo, _hub);

        private static PaymentEntity NewCvsPayment(Guid ownerId) => new()
        {
            Id = Guid.NewGuid(),
            OrderId = Guid.NewGuid(),
            Provider = PaymentProvider.CVS,
            Status = PaymentStatus.Pending,
            Amount = 100,
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            Order = new OrderEntity { UserId = ownerId, OrderNo = "DV-TEST0001" }
        };

        // ── ConfirmCVSPaymentAsync：只能確認自己的付款 ───────────

        [Fact]
        public async Task ConfirmCVS_NotOwner_Throws403_AndDoesNotUpdate()
        {
            var payment = NewCvsPayment(ownerId: Guid.NewGuid());
            _paymentRepo.GetByIdAsync(payment.Id).Returns(Task.FromResult(payment));

            var act = () => CreateSut().ConfirmCVSPaymentAsync(Guid.NewGuid(), payment.Id);

            (await act.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(403);
            await _paymentRepo.DidNotReceive().UpdateAsync(Arg.Any<PaymentEntity>());
        }

        [Fact]
        public async Task ConfirmCVS_Owner_MarksPaid_AndUpdatesOrder()
        {
            var ownerId = Guid.NewGuid();
            var payment = NewCvsPayment(ownerId);
            _paymentRepo.GetByIdAsync(payment.Id).Returns(Task.FromResult(payment));

            var result = await CreateSut().ConfirmCVSPaymentAsync(ownerId, payment.Id);

            result.Status.Should().Be(PaymentStatus.Paid);
            await _orderRepo.Received(1).UpdateStatusAsync(payment.OrderId, OrderStatus.Paid);
        }

        // ── GetByOrderIdAsync：只能看自己的訂單 ─────────────────

        [Fact]
        public async Task GetByOrderId_NotOwner_Throws403()
        {
            var order = new OrderEntity { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), OrderNo = "DV-TEST0001" };
            _orderRepo.GetByIdAsync(order.Id).Returns(Task.FromResult<OrderEntity?>(order));

            var act = () => CreateSut().GetByOrderIdAsync(Guid.NewGuid(), order.Id);

            (await act.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(403);
        }

        // ── ValidateCard：純函式，Checkout 與舊 Pay 共用 ─────────

        [Fact]
        public void ValidateCard_Valid_DoesNotThrow()
        {
            var nextYear = (DateTime.UtcNow.Year + 1) % 100;

            var act = () => PaymentService.ValidateCard("4111 1111 1111 1111", "Test", $"12/{nextYear:D2}", "123");

            act.Should().NotThrow();
        }

        [Theory]
        [InlineData(null, "Test", "12/99", "123", "請填寫完整信用卡資訊")]
        [InlineData("123", "Test", "12/99", "123", "信用卡卡號格式錯誤，需為 16 位數字")]
        [InlineData("4111111111111111", "Test", "12/99", "12", "CVV 格式錯誤")]
        [InlineData("4111111111111111", "Test", "13/99", "123", "到期日格式錯誤，請使用 MM/YY")]
        [InlineData("4111111111111111", "Test", "01/20", "123", "信用卡已過期")]
        public void ValidateCard_Invalid_ThrowsWithMessage(
            string? cardNumber, string? holder, string? expiry, string? cvv, string expectedMessage)
        {
            var act = () => PaymentService.ValidateCard(cardNumber, holder, expiry, cvv);

            act.Should().Throw<AppException>().WithMessage(expectedMessage);
        }
    }
}
