using System;
using System.Collections.Generic;

namespace Hotelbooking.Database.Models;

public partial class TblRoomPrice
{
    public int RoomPriceId { get; set; }

    public int RoomTypeId { get; set; }

    public string PriceName { get; set; } = null!;

    public DateOnly EffectiveDate { get; set; }

    public bool Status { get; set; }

    /// <summary>
    /// "Nightly" or "Hourly"
    /// </summary>
    public string PricingType { get; set; } = "Nightly";

    /// <summary>
    /// Base nightly rate for standard overnight stays under this schedule.
    /// </summary>
    public decimal? NightlyRate { get; set; }

    /// <summary>
    /// Hourly rate for this price schedule. NULL means hourly booking is
    /// not offered under this schedule.
    /// </summary>
    public decimal? HourlyRate { get; set; }

    /// <summary>
    /// Standard check-in time for this schedule (e.g. 14:00)
    /// </summary>
    public TimeOnly? CheckInTime { get; set; }

    /// <summary>
    /// Standard check-out time for this schedule (e.g. 12:00)
    /// </summary>
    public TimeOnly? CheckOutTime { get; set; }

    public virtual TblRoomType RoomType { get; set; } = null!;

    public virtual ICollection<TblRoomPriceDetail> TblRoomPriceDetails { get; set; } = [];
}
