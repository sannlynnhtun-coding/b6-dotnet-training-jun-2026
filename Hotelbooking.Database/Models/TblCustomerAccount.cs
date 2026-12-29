using System;

namespace Hotelbooking.Database.Models;

/// <summary>
/// Customer portal login record.
/// One-to-one with TblCustomer.
/// Added as a partial class — the scaffolded models are never modified.
/// </summary>
public partial class TblCustomerAccount
{
    public int CustomerAccountId { get; set; }

    /// <summary>FK to TblCustomer (one-to-one, unique).</summary>
    public int CustomerId { get; set; }

    /// <summary>Unique email used as the customer login identifier.</summary>
    public string Email { get; set; } = null!;

    /// <summary>PBKDF2 hash via IPasswordHasher — never plaintext.</summary>
    public string PasswordHash { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    public int FailedLoginAttempts { get; set; } = 0;

    public DateTime? LockoutEndUtc { get; set; }

    public DateTime? LastLoginDate { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedDate { get; set; }

    // Navigation property
    public virtual TblCustomer? Customer { get; set; }
}
