namespace Hotelbooking.Database.Models;

/// <summary>
/// Partial extension for TblCustomer — adds navigation to TblCustomerAccount and account status.
/// The scaffolded TblCustomer.cs is never modified.
/// </summary>
public partial class TblCustomer
{
    /// <summary>
    /// Active/Inactive status for customer record. Inactive customers cannot log in or create bookings.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// The customer's portal login account, if they have registered one.
    /// Null means the customer was created by staff or via public booking
    /// and has not yet registered a portal account.
    /// </summary>
    public virtual TblCustomerAccount? CustomerAccount { get; set; }
}
