using System;

namespace Hotelbooking.Database.Models;

/// <summary>
/// Partial extension for TblBookingDetail — adds manual early check-in and late check-out tracking.
/// Preserves scaffolded model files without re-scaffolding.
/// </summary>
public partial class TblBookingDetail
{
    /// <summary>
    /// Standard configured check-in time on arrival date (e.g., 14:00).
    /// </summary>
    public DateTime? StandardCheckInDateTime { get; set; }

    /// <summary>
    /// Actual or agreed early check-in time requested/granted.
    /// </summary>
    public DateTime? ActualCheckInDateTime { get; set; }

    /// <summary>
    /// Number of minutes arrived earlier than standard check-in.
    /// </summary>
    public int? EarlyCheckInMinutes { get; set; }

    /// <summary>
    /// Agreed manual early check-in charge entered by hotel staff.
    /// </summary>
    public decimal EarlyCheckInCharge { get; set; } = 0m;

    /// <summary>
    /// Remarks or policy justification for early check-in.
    /// </summary>
    public string? EarlyCheckInRemarks { get; set; }

    /// <summary>
    /// Standard configured check-out time on departure date (e.g., 12:00).
    /// </summary>
    public DateTime? StandardCheckOutDateTime { get; set; }

    /// <summary>
    /// Actual or agreed late check-out time requested/granted.
    /// </summary>
    public DateTime? ActualCheckOutDateTime { get; set; }

    /// <summary>
    /// Number of minutes departing later than standard check-out.
    /// </summary>
    public int? LateCheckOutMinutes { get; set; }

    /// <summary>
    /// Agreed manual late check-out charge entered by hotel staff.
    /// </summary>
    public decimal LateCheckOutCharge { get; set; } = 0m;

    /// <summary>
    /// Remarks or policy justification for late check-out.
    /// </summary>
    public string? LateCheckOutRemarks { get; set; }
}

