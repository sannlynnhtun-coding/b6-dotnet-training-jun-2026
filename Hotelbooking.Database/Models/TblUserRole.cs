using System;

namespace Hotelbooking.Database.Models;

public partial class TblUserRole
{
    public int UserRoleId { get; set; }

    public int UserId { get; set; }

    public int RoleId { get; set; }

    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;

    public virtual TblUser User { get; set; } = null!;

    public virtual TblRole Role { get; set; } = null!;
}
