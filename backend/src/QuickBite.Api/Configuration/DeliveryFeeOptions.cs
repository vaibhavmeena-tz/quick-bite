using System.ComponentModel.DataAnnotations;

namespace QuickBite.Api.Configuration;

/// <summary>
/// The "DeliveryFee" section of appsettings.json. Checked when the app starts, because a missing
/// fee should stop a deployment, not quietly become 0 on a customer's bill.
/// </summary>
public sealed class DeliveryFeeOptions
{
    public const string Section = "DeliveryFee";

    [Required, Range(0d, 10_000d)]
    public decimal? Amount { get; init; }

    [Required, Range(0d, 1_000_000d)]
    public decimal? FreeFrom { get; init; }
}
