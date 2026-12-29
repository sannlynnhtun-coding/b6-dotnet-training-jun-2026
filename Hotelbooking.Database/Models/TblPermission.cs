using System;
using System.Collections.Generic;

namespace Hotelbooking.Database.Models;

public partial class TblPermission
{
    public int PermissionId { get; set; }

    public string PermissionKey { get; set; } = null!;

    public string ModuleName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<TblRolePermission> TblRolePermissions { get; set; } = new List<TblRolePermission>();
}
