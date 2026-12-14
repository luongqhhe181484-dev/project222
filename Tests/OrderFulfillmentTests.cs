using SellerPlatform.Models;
using SellerPlatform.Services;
using Xunit;
using static SellerPlatform.Models.FulfillmentStatus;
using static SellerPlatform.Services.OrderActionOutcome;

namespace SellerPlatform.Tests;

public class OrderFulfillmentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);

    private static OrderTable Sale() => new()
    {
        Id = 12, BuyerId = 4, Status = Pending, OrderDate = Now.UtcDateTime, TotalPrice = 200,
        Address = new Address { UserId = 4, Street = "12 Test", City = "Hà Nội" },
        OrderItems = { Item(1, 30) },
        Payments = { new Payment { Status = "Paid", Amount = 200 } }
    };

    private static OrderItem Item(int sellerId, decimal fee) => new()
    {
        Quantity = 1, UnitPrice = 100,
        Product = new Product { SellerId = sellerId, ShippingType = "FlatRate", ShippingCost = fee }
    };

    [Fact]
    public void ConfirmingTwiceKeepsOneLabelAndOriginalAddress()
    {
        var order = Sale();
        order.OrderItems.Add(Item(1, 15));
        var flow = new OrderFulfillment(order, 1, Now);
        Assert.Equal(RejectedAction, flow.Advance(Delivered, null).Outcome);
        Assert.Equal(Changed, flow.Advance(Confirmed, null).Outcome);
        flow.ApplyToOrder();
        var number = flow.Parcel.TrackingNumber;
        order.Address!.Street = "Changed";
        var again = new OrderFulfillment(order, 1, Now);
        Assert.Equal(Unchanged, again.Advance(Confirmed, null).Outcome);
        Assert.Equal(Unchanged, again.PrepareLabel().Outcome);
        Assert.Single(order.ShippingInfos);
        Assert.NotNull(number);
        Assert.Equal(number, again.Parcel.TrackingNumber);
        Assert.Equal("12 Test, Hà Nội", again.Parcel.LabelAddress);
        Assert.Equal(30m, again.Fee);
        Assert.Equal(15m, again.Discount);
        Assert.Equal(200m, order.TotalPrice);
    }

    [Fact]
    public void DeliveryCannotReleaseOtherSellersFunds()
    {
        var order = Sale();
        order.OrderItems.Add(Item(2, 20));
        var payment = order.Payments.Single();
        foreach (var seller in new[] { 1, 2 })
        {
            var flow = new OrderFulfillment(order, seller, Now);
            Assert.Equal(Pending, flow.Status);
            Assert.Single(flow.Items);
            foreach (var step in new[] { Confirmed, Packed, HandedOver, Shipping, Delivered })
            {
                var previous = flow.Status;
                Assert.Equal(Changed, flow.Advance(step, null).Outcome);
                flow.ApplyToOrder();
                EscrowService.ApplyFulfillment(order, payment, previous, step, Now.UtcDateTime);
                if (seller == 1) Assert.Null(payment.HeldUntil);
            }
        }
        Assert.Equal(Delivered, order.Status);
        Assert.Equal(Now.AddDays(3).UtcDateTime, payment.HeldUntil);
        Assert.Equal(2, order.ShippingInfos.Select(s => s.TrackingNumber).Distinct().Count());
    }

    [Theory]
    [InlineData("Paid", Pending)]
    [InlineData("Pending", Cancelled)]
    public void ExpiredRequestDependsOnPayment(string paymentStatus, string expected)
    {
        var order = Sale();
        order.Payments.Single().Status = paymentStatus;
        var flow = new OrderFulfillment(order, 1, Now);
        Assert.Equal(Changed, flow.RequestCancellation("ChangedMind").Outcome);
        flow.ApplyToOrder();
        var later = new OrderFulfillment(order, 1, Now.AddDays(3));
        Assert.Equal(RejectedAction, later.Advance(Confirmed, null).Outcome);
        Assert.Equal(Changed, later.ResolveCancellation(null).Outcome);
        Assert.Equal(expected, later.Status);
    }

    [Theory]
    [InlineData("International", AtHub)]
    [InlineData("Authentication", Inspecting)]
    public void SellerCannotCertifyTheirOwnShipment(string route, string stage)
    {
        var order = Sale();
        order.Status = HandedOver;
        order.ShippingInfos.Add(new ShippingInfo { SellerId = 1, Route = route, LabelAddress = "Center" });
        var flow = new OrderFulfillment(order, 1, Now);
        Assert.Equal(RejectedAction, flow.Advance(stage, null).Outcome);
        Assert.Equal(RejectedAction, flow.Advance(Shipping, null, true).Outcome);
        Assert.Equal(Changed, flow.Advance(stage, null, true).Outcome);
        Assert.Equal(RejectedAction, flow.Advance(Shipping, null).Outcome);
        Assert.Equal(Changed, flow.Advance(Shipping, null, true).Outcome);
    }

    [Fact]
    public void PickupRequiresBuyerCodeAndDoesNotGenerateLabel()
    {
        var order = Sale();
        order.Address = null;
        order.OrderItems.Single().Product!.ShippingType = "LocalPickup";
        var flow = new OrderFulfillment(order, 1, Now);
        Assert.Equal(Changed, flow.Advance(Confirmed, null).Outcome);
        Assert.Equal(Changed, flow.Advance(ReadyForPickup, null).Outcome);
        Assert.Null(flow.Parcel.TrackingNumber);
        var code = flow.Parcel.PickupCode;
        Assert.Matches("^[0-9]{6}$", code!);
        Assert.Equal(InvalidCode, flow.Advance(Delivered, code == "123456" ? "999999" : "123456").Outcome);
        Assert.Equal(Changed, flow.Advance(Delivered, code).Outcome);
        Assert.Null(flow.Parcel.PickupCode);
    }

    [Fact]
    public void DamagedItemCanBeReturnedOnlyOnceAndRequiresReceipt()
    {
        var order = Sale();
        order.Status = Delivered;
        order.OrderItems.Single().Product!.ReturnPolicy = "NoReturns";
        var flow = new OrderFulfillment(order, 1, Now);
        Assert.Equal(RejectedAction, flow.RequestReturn("ChangedMind").Outcome);
        Assert.Equal(Changed, flow.RequestReturn("Damaged").Outcome);
        Assert.Equal(RejectedAction, flow.RequestReturn("Damaged").Outcome);
        Assert.Equal(Changed, flow.ApproveReturn(new Address { Street = "Store", City = "Hà Nội" }).Outcome);
        Assert.Equal(RejectedAction, flow.ReceiveReturn().Outcome);
        Assert.Equal(Changed, flow.SendReturn().Outcome);
        Assert.Equal(Delivered, flow.Status);
        Assert.Equal(Changed, flow.ReceiveReturn().Outcome);
        Assert.Equal(Returned, flow.Status);
    }

    private const OrderActionOutcome RejectedAction = OrderActionOutcome.Rejected;
}
