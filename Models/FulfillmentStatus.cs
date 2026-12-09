namespace SellerPlatform.Models;

public static class FulfillmentStatus
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Shipping = "Shipping";
    public const string Delivered = "Delivered";
    public const string Failed = "Failed";
    public const string PartiallyDelivered = "PartiallyDelivered";

    public static string Label(string status) => status switch
    {
        Pending => "Chờ xác nhận",
        Confirmed => "Đã xác nhận",
        Shipping => "Đang giao",
        Delivered => "Giao thành công",
        Failed => "Giao thất bại",
        PartiallyDelivered => "Giao một phần",
        _ => status
    };

    public static string[] Next(string current) => current switch
    {
        Pending => [Confirmed],
        Confirmed => [Shipping],
        Shipping => [Delivered, Failed],
        _ => []
    };

    public static bool HasLabel(string status) => status is Confirmed or Shipping or Delivered or Failed;

    // Each seller handles one parcel. Keep the buyer's overall order open until all parcels finish.
    public static string Overall(IReadOnlyCollection<string> states)
    {
        var first = states.First();
        if (states.All(s => s == first)) return first;
        if (states.All(s => s is Delivered or Failed)) return PartiallyDelivered;
        if (states.Any(s => s is Shipping or Delivered or Failed)) return Shipping;
        return Pending;
    }
}
