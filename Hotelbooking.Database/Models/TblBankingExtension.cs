namespace Hotelbooking.Database.Models;

/// <summary>
/// Partial extension for TblBanking — adds QR code image path.
/// Matches the ALTER TABLE column in Stage1_DatabaseChanges.sql Script C.
/// The scaffolded TblBanking.cs is never modified.
/// </summary>
public partial class TblBanking
{
    /// <summary>
    /// Relative server-side path to the bank / KBZPay QR image.
    /// e.g. "qrcodes/kbzpay.png"
    /// Displayed to customers on the payment page.
    /// </summary>
    public string? QrImagePath { get; set; }
}
