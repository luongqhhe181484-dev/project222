using System.Security.Cryptography;
using SellerPlatform.Models;
using static SellerPlatform.Models.FulfillmentStatus;

namespace SellerPlatform.Services;

// Phạm vi xử lý là toàn bộ sản phẩm của một cửa hàng trong cùng đơn mua.
internal sealed class OrderFulfillment
{
    private readonly OrderTable order;
    private readonly int sellerId;
    private readonly DateTimeOffset now;
    private readonly bool mixed;
    private readonly bool hasOpenCase;
    private readonly int returnDays;

    public List<OrderItem> Items { get; }
    public ShippingInfo Parcel { get; }
    public ReturnRequest? Return { get; private set; }
    public Payment? Payment { get; }
    public string Status => Parcel.Status!;
    public bool Pickup { get; }
    public bool ViaCenter => Parcel.Route is "International" or "Authentication";
    public bool ValidAddress { get; }
    public decimal? Fee { get; }
    public decimal? Discount { get; }
    public string? FulfillmentBlock { get; }
    public bool CancellationPending => Parcel.CancellationStatus == "Requested";
    public DateTimeOffset? RespondBy => Parcel.CancellationRequestedAt?.AddDays(3);
    public bool CanCancel => Status is Pending or Confirmed or Packed or ReadyForPickup
        && !hasOpenCase && Return == null && !CancellationPending
        && (order.OrderDate == null || order.OrderDate >= now.UtcDateTime.AddDays(-30));
    public bool CanRequestCancellation => CanCancel && Parcel.CancellationRequestedAt == null
        && Items.All(i => i.Product?.IsAuction != true);
    public bool CanCancelUnpaid => CanCancel && IsUnpaid
        && order.OrderDate?.Date.AddDays(5) <= now.UtcDateTime.Date;
    public bool CanReturn => Status == Delivered && Return == null && !hasOpenCase
        && WithinWindow(Math.Max(30, returnDays));
    public bool CanChangeMind => CanReturn && returnDays > 0 && WithinWindow(returnDays);

    // Các đơn mẫu cũ chưa có bản ghi Payment. Nếu đã có, chỉ chuyển hàng khi
    // thanh toán được xác nhận hoặc người mua chọn trả tiền khi nhận hàng.
    private bool IsCod => Payment?.Method?.Trim().ToLowerInvariant() is "cod" or "cashondelivery";
    private bool IsUnpaid => Payment != null && !IsPaid(Payment) && !IsCod;
    // NV4: RequireImmediatePayment — true (default) = block fulfillment khi chưa trả tiền;
    //      false = seller cho phép xử lý đơn trước, không block (giao hàng thu tiền sau / tin tưởng buyer).
    //      null trên Product = chưa có feature → coi như true để an toàn.
    private bool RequiresImmediatePayment =>
        Items.All(i => i.Product?.RequireImmediatePayment != false);
    public string? PaymentLabel => Payment switch
    {
        null => null,
        { ReleaseStatus: "Refunded" } or { Status: "Refunded" } => "Đã hoàn tiền",
        { Status: "Failed" } => "Thanh toán thất bại",
        { Status: "Cancelled" } => "Thanh toán đã hủy",
        _ when IsPaid(Payment) => "Đã thanh toán",
        _ when IsCod => "Thanh toán khi nhận hàng",
        _ => "Chờ thanh toán"
    };

    public static bool IsPaid(Payment payment) =>
        payment.Status?.Trim().ToLowerInvariant() is "paid" or "completed" or "success" or "succeeded"
        || (string.IsNullOrWhiteSpace(payment.Status) && payment.PaidAt.HasValue);

    public OrderFulfillment(OrderTable order, int sellerId, DateTimeOffset now)
    {
        this.order = order;
        this.sellerId = sellerId;
        this.now = now;
        Items = order.OrderItems.Where(i => i.Product?.SellerId == sellerId).OrderBy(i => i.Id).ToList();
        mixed = Items.Count != order.OrderItems.Count;
        Parcel = order.ShippingInfos.Where(s => s.SellerId == sellerId || (!mixed && s.SellerId == null))
            .OrderByDescending(s => s.SellerId == sellerId)
            .ThenByDescending(s => !string.IsNullOrWhiteSpace(s.TrackingNumber)).ThenBy(s => s.Id)
            .FirstOrDefault() ?? new ShippingInfo();
        Parcel.Status = (mixed ? Parcel.Status ?? order.Status : order.Status) ?? Pending;
        Payment = order.Payments.OrderByDescending(p => p.Id).FirstOrDefault();
        Return = order.ReturnRequests.Where(r => r.SellerId == sellerId || (!mixed && r.SellerId == null))
            .OrderByDescending(r => r.Id).FirstOrDefault();
        hasOpenCase = order.Disputes.Any(d => d.Status is "Open" or "Pending")
            || (mixed && order.ReturnRequests.Any(r => r.SellerId == null));
        ValidAddress = !string.IsNullOrWhiteSpace(Parcel.LabelAddress) ||
            (!ViaCenter && order.Address is { } address && (address.UserId == null || address.UserId == order.BuyerId)
                && !string.IsNullOrWhiteSpace(address.Street) && !string.IsNullOrWhiteSpace(address.City));

        Pickup = Parcel.LocalPickup ?? (string.IsNullOrWhiteSpace(Parcel.TrackingNumber)
            && Items.All(i => i.Product!.ShippingType == "LocalPickup"));
        returnDays = Parcel.ReturnDays ?? Items.Min(i => i.Product!.ReturnPolicy switch
        {
            "NoReturns" => 0, "Returns60Days" => 60, _ => 30
        });
        // Ước tính một kiện theo mức phí cố định cao nhất, không sửa số tiền đã thu.
        if (Parcel.ShippingFee.HasValue)
        {
            Fee = Parcel.ShippingFee;
            Discount = Parcel.ShippingDiscount;
        }
        else if (!Pickup && Items.All(i => i.Product!.ShippingType == "FreeShipping"
            || (i.Product.ShippingType == "FlatRate" && i.Product.ShippingCost >= 0)))
        {
            static decimal Rate(OrderItem item) => item.Product!.ShippingType == "FlatRate"
                ? item.Product.ShippingCost!.Value : 0m;
            Fee = Items.Max(Rate);
            Discount = Items.Sum(i => Rate(i) * Math.Max(1, i.Quantity ?? 1)) - Fee;
        }

        if (CancellationPending)
            FulfillmentBlock = "Hãy xử lý yêu cầu hủy trước khi tiếp tục.";
        else if (Status is Pending or Confirmed or Packed or ReadyForPickup)
        {
            if (Payment?.ReleaseStatus == "Refunded" || Payment?.Status is "Refunded" or "Cancelled" or "Failed")
                FulfillmentBlock = "Thanh toán đã hủy, hoàn tiền hoặc thất bại.";
            else if (IsUnpaid && RequiresImmediatePayment)
                FulfillmentBlock = "Chờ người mua thanh toán trước khi xử lý đơn.";
            else if (ViaCenter && (Pickup || !ValidAddress))
                FulfillmentBlock = "Cần địa chỉ trung tâm hợp lệ cho tuyến vận chuyển này.";
            else if (Parcel.LocalPickup == null && !Pickup && Items.Any(i => i.Product!.ShippingType == "LocalPickup"))
                FulfillmentBlock = "Cần tách sản phẩm nhận tại cửa hàng và sản phẩm giao tận nơi trước khi xử lý.";
            else if (!Pickup && !ValidAddress)
                FulfillmentBlock = "Đơn hàng thiếu địa chỉ nhận hợp lệ.";
        }
    }

    private bool WithinWindow(int days)
    {
        var delivered = Parcel.DeliveredAt?.UtcDateTime ?? order.OrderDate;
        return delivered.HasValue && delivered.Value.AddDays(days) >= now.UtcDateTime;
    }

    public static string FormatAddress(Address address) => string.Join(", ",
        new[] { address.Street, address.State, address.City, address.Country }
            .Where(v => !string.IsNullOrWhiteSpace(v)).Distinct());

    public OrderActionResult Advance(string? target, string? code, bool fromCarrier = false)
    {
        if (target == Status) return OrderActionResult.Saved;
        if (!Next(Status, Pickup, Parcel.Route).Contains(target)) return OrderActionResult.Invalid;
        if (ViaCenter && !fromCarrier && Status is HandedOver or AtHub or Inspecting or Shipping)
            return OrderActionResult.Reject("Chờ cập nhật từ trung tâm vận chuyển hoặc kiểm định.");
        if (FulfillmentBlock != null) return OrderActionResult.Reject(FulfillmentBlock);
        if (Status == ReadyForPickup)
        {
            if (string.IsNullOrWhiteSpace(code) || code.Length != 6)
                return OrderActionResult.Reject("Nhập đủ 6 chữ số do người mua cung cấp.");
            if (Parcel.PickupCode != code)
            {
                Parcel.PickupAttempts = (Parcel.PickupAttempts ?? 0) + 1;
                if (Parcel.PickupAttempts >= 5) NewPickupCode();
                return new(OrderActionOutcome.InvalidCode, "Mã nhận hàng sai. Hãy kiểm tra mã hiện tại với người mua.");
            }
            Parcel.PickupCode = null;
        }

        if (target == Confirmed)
        {
            Parcel.LocalPickup = Pickup;
            Parcel.ReturnDays = returnDays;
            Parcel.ShippingFee = Fee;
            Parcel.ShippingDiscount = Discount;
        }
        if (target == ReadyForPickup) NewPickupCode();
        if (!Pickup && ValidAddress && target is Confirmed or Packed or HandedOver or Shipping) EnsureLabel();
        if (target == HandedOver && !ViaCenter) Parcel.EstimatedArrival ??= now.UtcDateTime.AddDays(3);
        if (target == Delivered) Parcel.DeliveredAt = now;
        var description = (Status, target) switch
        {
            (Inspecting, Shipping) => "Đạt kiểm định · Đang giao cho người mua",
            (AtHub, Shipping) => "Đã thông quan · Đang vận chuyển quốc tế",
            _ => Label(target!)
        };
        Parcel.Status = target;
        return OrderActionResult.Change(description);
    }

    private void NewPickupCode()
    {
        Parcel.PickupCode = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
        Parcel.PickupAttempts = 0;
    }

    public OrderActionResult PrepareLabel()
    {
        if (Pickup || !HasLabel(Status) || !ValidAddress || FulfillmentBlock != null)
            return OrderActionResult.Invalid;
        if (!string.IsNullOrWhiteSpace(Parcel.TrackingNumber)) return OrderActionResult.Saved;
        EnsureLabel();
        return OrderActionResult.Change("Đã tạo phiếu vận chuyển");
    }

    private void EnsureLabel()
    {
        if (string.IsNullOrWhiteSpace(Parcel.LabelAddress) && !ViaCenter && order.Address is { } address)
        {
            Parcel.LabelAddress = FormatAddress(address);
            Parcel.LabelRecipient = address.FullName;
            Parcel.LabelPhone = address.Phone;
        }
        if (string.IsNullOrWhiteSpace(Parcel.TrackingNumber))
        {
            Parcel.TrackingNumber = $"SIM-{order.Id:D6}-{sellerId:D4}";
            Parcel.Carrier = "SellerHub Express (giả lập)";
        }
    }

    public OrderActionResult RequestCancellation(string? reason)
    {
        if (!CanRequestCancellation || reason is not ("ChangedMind" or "CheckoutMistake" or "CannotCollect")
            || (reason == "CannotCollect" && !Pickup))
            return OrderActionResult.Invalid;
        Parcel.CancellationRequestedAt = now;
        Parcel.CancellationStatus = "Requested";
        Parcel.CancellationReason = reason;
        return OrderActionResult.Change("Người mua yêu cầu hủy đơn · " + ReasonLabel(reason));
    }

    public OrderActionResult Cancel(string? reason)
    {
        if (!CanCancel || reason is not ("OutOfStock" or "WrongAddress" or "Unpaid"))
            return OrderActionResult.Invalid;
        if (reason == "Unpaid" && !CanCancelUnpaid || reason == "WrongAddress" && (Pickup || ViaCenter))
            return OrderActionResult.Invalid;
        Parcel.CancellationReason = reason;
        Parcel.CancellationStatus = "SellerCancelled";
        Parcel.Status = Cancelled;
        Parcel.PickupCode = null;
        return OrderActionResult.Change("Người bán hủy đơn · " + ReasonLabel(reason));
    }

    public OrderActionResult ResolveCancellation(bool? accept)
    {
        if (!CancellationPending || hasOpenCase || Return != null ||
            Status is not (Pending or Confirmed or Packed or ReadyForPickup))
            return OrderActionResult.Invalid;
        var expired = RespondBy <= now;
        if (!expired && accept == null) return OrderActionResult.Invalid;
        var cancel = expired ? IsUnpaid : accept == true;
        if (cancel)
        {
            Parcel.Status = Cancelled;
            Parcel.PickupCode = null;
            Parcel.CancellationStatus = "Accepted";
            return OrderActionResult.Change(expired ? "Đã hủy đơn chưa thanh toán khi hết hạn phản hồi" : "Đã đồng ý hủy đơn");
        }
        Parcel.CancellationStatus = expired ? "Expired" : "Declined";
        return OrderActionResult.Change(expired ? "Yêu cầu hủy đã hết hạn" : "Người bán từ chối yêu cầu hủy");
    }

    public OrderActionResult RequestReturn(string? reason)
    {
        if (!CanReturn || reason is not ("ChangedMind" or "Damaged" or "NotAsDescribed"))
            return OrderActionResult.Invalid;
        if (reason == "ChangedMind" && !CanChangeMind) return OrderActionResult.Invalid;
        Return = new ReturnRequest
        {
            SellerId = sellerId, UserId = order.BuyerId, Reason = reason,
            Status = "Requested", CreatedAt = now.UtcDateTime
        };
        order.ReturnRequests.Add(Return);
        return OrderActionResult.Change("Yêu cầu trả hàng · " + ReasonLabel(reason));
    }

    public OrderActionResult ApproveReturn(Address? destination)
    {
        if (Return?.Status != "Requested" || Status != Delivered || hasOpenCase) return OrderActionResult.Invalid;
        if (destination == null || string.IsNullOrWhiteSpace(destination.Street) || string.IsNullOrWhiteSpace(destination.City))
            return OrderActionResult.Reject("Hãy cập nhật địa chỉ nhận hàng trả của cửa hàng.");
        Return.Status = "Approved";
        Return.TrackingNumber = $"RMA-{Return.Id:D6}-{sellerId:D4}";
        Return.ReturnAddress = FormatAddress(destination);
        return OrderActionResult.Change("Đã duyệt trả hàng và cấp phiếu gửi trả");
    }

    public OrderActionResult SendReturn()
    {
        if (Return?.Status != "Approved" || Status != Delivered) return OrderActionResult.Invalid;
        Return.Status = "InTransit";
        return OrderActionResult.Change("Người mua đã gửi trả hàng");
    }

    public OrderActionResult ReceiveReturn()
    {
        if (Return?.Status != "InTransit" || Status != Delivered) return OrderActionResult.Invalid;
        Return.Status = "Received";
        Parcel.Status = Returned;
        return OrderActionResult.Change("Cửa hàng đã nhận lại hàng");
    }

    public static string ReasonLabel(string? reason) => reason switch
    {
        "ChangedMind" => "Đổi ý",
        "CheckoutMistake" => "Đặt nhầm",
        "CannotCollect" => "Không thể đến nhận",
        "WrongAddress" => "Sai địa chỉ giao hàng",
        "OutOfStock" => "Hết hàng",
        "Unpaid" => "Quá hạn thanh toán",
        "Damaged" => "Hàng hư hỏng",
        "NotAsDescribed" => "Hàng không đúng mô tả",
        _ => "Lý do khác"
    };

    public void ApplyToOrder()
    {
        // Lưu trạng thái ban đầu của từng shop trước khi thay đổi trạng thái chung.
        var previous = order.Status ?? Pending;
        Parcel.SellerId = sellerId;
        if (!order.ShippingInfos.Contains(Parcel)) order.ShippingInfos.Add(Parcel);
        if (!mixed)
        {
            order.Status = Status;
            return;
        }

        var states = new List<string>();
        foreach (var owner in order.OrderItems.Select(i => i.Product?.SellerId).Distinct())
        {
            if (owner == null)
            {
                states.Add(previous);
                continue;
            }
            var other = order.ShippingInfos.FirstOrDefault(s => s.SellerId == owner);
            if (other == null)
            {
                other = new ShippingInfo { SellerId = owner, Status = previous };
                order.ShippingInfos.Add(other);
            }
            other.Status ??= previous;
            states.Add(other.Status);
        }
        order.Status = Overall(states);
    }
}
