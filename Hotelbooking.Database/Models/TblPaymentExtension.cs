namespace Hotelbooking.Database.Models;

/// <summary>
/// Partial extension for TblPayment — adds voucher upload and verification fields.
/// Matches the ALTER TABLE columns in Stage1_DatabaseChanges.sql Script B.
/// The scaffolded TblPayment.cs is never modified.
/// </summary>
public partial class TblPayment
{
    /// <summary>
    /// Relative server-side path to the uploaded voucher file.
    /// e.g. "vouchers/a1b2c3d4.jpg"
    /// Null = no voucher uploaded.
    /// </summary>
    public string? VoucherImagePath { get; set; }

    /// <summary>Staff username or full name who verified this payment.</summary>
    public string? VerifiedBy { get; set; }

    /// <summary>UTC timestamp when the payment was approved or rejected by staff.</summary>
    public DateTime? VerifiedDate { get; set; }

    /// <summary>Staff notes recorded during approval or rejection.</summary>
    public string? VerificationNotes { get; set; }
}
