using System;

namespace Hotelbooking.Database.Models;

public partial class TblRolePermission
{
    public int RolePermissionId { get; set; }

    public int RoleId { get; set; }

    public int PermissionId { get; set; }

    public virtual TblRole Role { get; set; } = null!;

    public virtual TblPermission Permission { get; set; } = null!;
}
