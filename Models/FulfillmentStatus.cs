namespace SellerPlatform.Models;

public static class FulfillmentStatus
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Packed = "Packed";
    public const string HandedOver = "HandedOver";
    public const string AtHub = "AtHub";
    public const string Inspecting = "Inspecting";
    public const string Rejected = "Rejected";
    public const string ReadyForPickup = "ReadyForPickup";
    public const string Shipping = "Shipping";
    public const string Delivered = "Delivered";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
    public const string Returned = "Returned";
    public const string PartiallyDelivered = "PartiallyDelivered";

    public static readonly string[] SellerStates =
        [Pending, Confirmed, Packed, ReadyForPickup, HandedOver, AtHub, Inspecting, Shipping, Delivered, Failed, Rejected, Cancelled, Returned];

    public static string Label(string status) => status switch
    {
        Pending => "Chờ xác nhận",
        Confirmed => "Đã xác nhận",
        Packed => "Đã đóng gói",
        ReadyForPickup => "Chờ khách đến nhận",
        HandedOver => "Đã bàn giao vận chuyển",
        AtHub => "Đã đến kho trung chuyển",
        Inspecting => "Đang kiểm định",
        Rejected => "Không đạt kiểm định",
        Shipping => "Đang giao",
        Delivered => "Giao thành công",
        Failed => "Giao thất bại",
        Cancelled => "Đã hủy",
        Returned => "Đã nhận lại hàng",
        PartiallyDelivered => "Đã xử lý một phần",
        _ => status
    };

    public static string[] Next(string current, bool pickup, string? route = null) => current switch
    {
        Pending => [Confirmed],
        Confirmed when pickup => [ReadyForPickup],
        Confirmed => [Packed],
        Packed => [HandedOver],
        ReadyForPickup => [Delivered],
        HandedOver when route == "International" => [AtHub],
        HandedOver when route == "Authentication" => [Inspecting],
        HandedOver or AtHub => [Shipping],
        Inspecting => [Shipping, Rejected],
        Shipping => [Delivered, Failed],
        _ => []
    };

    public static bool HasLabel(string status) => status is Confirmed or Packed or HandedOver or AtHub or Inspecting or Shipping or Delivered or Failed;

    public static string Overall(IReadOnlyCollection<string> states)
    {
        var first = states.First();
        if (states.All(s => s == first)) return first;
        if (states.All(s => s is Delivered or Failed or Rejected or Cancelled or Returned)) return PartiallyDelivered;
        if (states.Any(s => s is HandedOver or AtHub or Inspecting or Shipping or Delivered or Failed or Rejected or Returned)) return Shipping;
        return states.Contains(Pending) ? Pending : Confirmed;
    }
}
