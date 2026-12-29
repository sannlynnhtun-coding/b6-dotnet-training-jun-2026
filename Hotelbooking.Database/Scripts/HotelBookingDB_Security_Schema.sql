-- ====================================================================================================
-- Database: HotelBookingDB
-- Description: Security, Authentication, RBAC, and Audit Logging Schema
-- Architecture: ASP.NET Core MVC (.NET 8) with Entity Framework Core (Database First)
-- ====================================================================================================

USE [HotelBookingDB];
GO

-- 1. TblUser
IF OBJECT_ID(N'dbo.TblUser', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TblUser (
        UserId INT IDENTITY(1,1) NOT NULL,
        Username VARCHAR(100) NOT NULL,
        PasswordHash NVARCHAR(500) NOT NULL,
        FullName NVARCHAR(150) NOT NULL,
        Email VARCHAR(150) NULL,
        Phone VARCHAR(50) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_TblUser_IsActive DEFAULT 1,
        MustChangePassword BIT NOT NULL CONSTRAINT DF_TblUser_MustChangePassword DEFAULT 0,
        FailedLoginAttempts INT NOT NULL CONSTRAINT DF_TblUser_FailedAttempts DEFAULT 0,
        LockoutEndUtc DATETIME2 NULL,
        LastLoginDate DATETIME2 NULL,
        CreatedDate DATETIME2 NOT NULL CONSTRAINT DF_TblUser_CreatedDate DEFAULT GETDATE(),
        UpdatedDate DATETIME2 NULL,
        CONSTRAINT PK_TblUser PRIMARY KEY CLUSTERED (UserId ASC),
        CONSTRAINT UQ_TblUser_Username UNIQUE NONCLUSTERED (Username ASC)
    );

    CREATE NONCLUSTERED INDEX IX_TblUser_Email ON dbo.TblUser (Email ASC);
    CREATE NONCLUSTERED INDEX IX_TblUser_IsActive ON dbo.TblUser (IsActive ASC);
END
GO

-- 2. TblRole
IF OBJECT_ID(N'dbo.TblRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TblRole (
        RoleId INT IDENTITY(1,1) NOT NULL,
        RoleName VARCHAR(100) NOT NULL,
        Description NVARCHAR(300) NULL,
        IsSystemRole BIT NOT NULL CONSTRAINT DF_TblRole_IsSystemRole DEFAULT 0,
        CreatedDate DATETIME2 NOT NULL CONSTRAINT DF_TblRole_CreatedDate DEFAULT GETDATE(),
        CONSTRAINT PK_TblRole PRIMARY KEY CLUSTERED (RoleId ASC),
        CONSTRAINT UQ_TblRole_RoleName UNIQUE NONCLUSTERED (RoleName ASC)
    );
END
GO

-- 3. TblPermission
IF OBJECT_ID(N'dbo.TblPermission', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TblPermission (
        PermissionId INT IDENTITY(1,1) NOT NULL,
        PermissionKey VARCHAR(100) NOT NULL,
        ModuleName VARCHAR(100) NOT NULL,
        Description NVARCHAR(300) NULL,
        CONSTRAINT PK_TblPermission PRIMARY KEY CLUSTERED (PermissionId ASC),
        CONSTRAINT UQ_TblPermission_PermissionKey UNIQUE NONCLUSTERED (PermissionKey ASC)
    );

    CREATE NONCLUSTERED INDEX IX_TblPermission_ModuleName ON dbo.TblPermission (ModuleName ASC);
END
GO

-- 4. TblUserRole
IF OBJECT_ID(N'dbo.TblUserRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TblUserRole (
        UserRoleId INT IDENTITY(1,1) NOT NULL,
        UserId INT NOT NULL,
        RoleId INT NOT NULL,
        AssignedDate DATETIME2 NOT NULL CONSTRAINT DF_TblUserRole_AssignedDate DEFAULT GETDATE(),
        CONSTRAINT PK_TblUserRole PRIMARY KEY CLUSTERED (UserRoleId ASC),
        CONSTRAINT FK_TblUserRole_TblUser FOREIGN KEY (UserId) REFERENCES dbo.TblUser (UserId) ON DELETE CASCADE,
        CONSTRAINT FK_TblUserRole_TblRole FOREIGN KEY (RoleId) REFERENCES dbo.TblRole (RoleId) ON DELETE CASCADE,
        CONSTRAINT UQ_TblUserRole_User_Role UNIQUE NONCLUSTERED (UserId ASC, RoleId ASC)
    );

    CREATE NONCLUSTERED INDEX IX_TblUserRole_UserId ON dbo.TblUserRole (UserId ASC);
    CREATE NONCLUSTERED INDEX IX_TblUserRole_RoleId ON dbo.TblUserRole (RoleId ASC);
END
GO

-- 5. TblRolePermission
IF OBJECT_ID(N'dbo.TblRolePermission', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TblRolePermission (
        RolePermissionId INT IDENTITY(1,1) NOT NULL,
        RoleId INT NOT NULL,
        PermissionId INT NOT NULL,
        CONSTRAINT PK_TblRolePermission PRIMARY KEY CLUSTERED (RolePermissionId ASC),
        CONSTRAINT FK_TblRolePermission_TblRole FOREIGN KEY (RoleId) REFERENCES dbo.TblRole (RoleId) ON DELETE CASCADE,
        CONSTRAINT FK_TblRolePermission_TblPermission FOREIGN KEY (PermissionId) REFERENCES dbo.TblPermission (PermissionId) ON DELETE CASCADE,
        CONSTRAINT UQ_TblRolePermission_Role_Permission UNIQUE NONCLUSTERED (RoleId ASC, PermissionId ASC)
    );

    CREATE NONCLUSTERED INDEX IX_TblRolePermission_RoleId ON dbo.TblRolePermission (RoleId ASC);
    CREATE NONCLUSTERED INDEX IX_TblRolePermission_PermissionId ON dbo.TblRolePermission (PermissionId ASC);
END
GO

-- 6. TblAuditLog
IF OBJECT_ID(N'dbo.TblAuditLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TblAuditLog (
        AuditLogId BIGINT IDENTITY(1,1) NOT NULL,
        UserId INT NULL,
        Username VARCHAR(100) NULL,
        Action VARCHAR(100) NOT NULL,
        Module VARCHAR(100) NOT NULL,
        Details NVARCHAR(MAX) NULL,
        IpAddress VARCHAR(50) NULL,
        TimestampUtc DATETIME2 NOT NULL CONSTRAINT DF_TblAuditLog_TimestampUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TblAuditLog PRIMARY KEY CLUSTERED (AuditLogId ASC),
        CONSTRAINT FK_TblAuditLog_TblUser FOREIGN KEY (UserId) REFERENCES dbo.TblUser (UserId) ON DELETE SET NULL
    );

    CREATE NONCLUSTERED INDEX IX_TblAuditLog_TimestampUtc ON dbo.TblAuditLog (TimestampUtc DESC);
    CREATE NONCLUSTERED INDEX IX_TblAuditLog_UserId ON dbo.TblAuditLog (UserId ASC);
    CREATE NONCLUSTERED INDEX IX_TblAuditLog_Action ON dbo.TblAuditLog (Action ASC);
    CREATE NONCLUSTERED INDEX IX_TblAuditLog_Module ON dbo.TblAuditLog (Module ASC);
END
GO

-- ====================================================================================================
-- SEED MASTER PERMISSIONS
-- ====================================================================================================
MERGE INTO dbo.TblPermission AS target
USING (VALUES
    -- Dashboard
    ('Dashboard.View', 'Dashboard', 'View management dashboard statistics'),
    -- Customers
    ('Customer.View', 'Customers', 'View customer details and list'),
    ('Customer.Create', 'Customers', 'Register new customers'),
    ('Customer.Edit', 'Customers', 'Edit customer information'),
    -- Rooms & Structure
    ('Room.View', 'Rooms', 'View room lists and details'),
    ('Room.Manage', 'Rooms', 'Create and modify hotel rooms'),
    ('RoomType.Manage', 'Rooms', 'Create and update room types'),
    ('RoomStatus.View', 'Rooms', 'View room availability and status'),
    ('RoomStatus.Update', 'Rooms', 'Update room status (Clean, Available, Maintenance)'),
    ('Floor.Manage', 'Rooms', 'Create and update hotel floor master records'),
    -- Pricing
    ('RoomPrice.View', 'Pricing', 'View room pricing plans'),
    ('RoomPrice.Manage', 'Pricing', 'Manage room prices and price detail rules'),
    ('ExtraBedPrice.Manage', 'Pricing', 'Manage extra bed pricing rules'),
    -- Services
    ('Service.View', 'Services', 'View available hotel services'),
    ('Service.Manage', 'Services', 'Create and modify hotel services and categories'),
    -- Bookings & Operations
    ('Booking.View', 'Bookings', 'View booking list, calendar, and details'),
    ('Booking.Create', 'Bookings', 'Create a new reservation'),
    ('Booking.Edit', 'Bookings', 'Modify existing reservation details'),
    ('Booking.Cancel', 'Bookings', 'Cancel a booking'),
    ('Booking.CheckIn', 'Operations', 'Perform guest check-in'),
    ('Booking.CheckOut', 'Operations', 'Perform guest check-out and billing'),
    ('RoomTransfer.Manage', 'Operations', 'Perform guest room transfer'),
    -- Payments & Banking
    ('Payment.View', 'Finance', 'View guest payments and receipts'),
    ('Payment.Create', 'Finance', 'Record payments and settle bills'),
    ('Payment.Refund', 'Finance', 'Issue payment refunds or adjustments'),
    ('Banking.Manage', 'Finance', 'Manage bank accounts and payment methods'),
    -- Reports
    ('Report.View', 'Reports', 'View operational reports'),
    ('Report.Financial', 'Reports', 'View financial and revenue reports'),
    -- Security & Administration
    ('Employee.View', 'Employees', 'View employee accounts'),
    ('Employee.Create', 'Employees', 'Create new employee accounts'),
    ('Employee.Edit', 'Employees', 'Update employee details and reset passwords'),
    ('Employee.Deactivate', 'Employees', 'Activate or deactivate employee accounts'),
    ('Role.View', 'Roles', 'View system roles and permissions'),
    ('Role.Manage', 'Roles', 'Create roles and assign permissions'),
    ('AuditLog.View', 'Audit', 'View security and system audit logs'),
    ('Settings.Manage', 'Settings', 'Manage hotel and system configuration')
) AS source (PermissionKey, ModuleName, Description)
ON target.PermissionKey = source.PermissionKey
WHEN MATCHED THEN
    UPDATE SET target.ModuleName = source.ModuleName, target.Description = source.Description
WHEN NOT MATCHED THEN
    INSERT (PermissionKey, ModuleName, Description)
    VALUES (source.PermissionKey, source.ModuleName, source.Description);
GO

-- ====================================================================================================
-- SEED DEFAULT SYSTEM ROLES
-- ====================================================================================================
MERGE INTO dbo.TblRole AS target
USING (VALUES
    ('Admin', 'Full authorized access to all hotel modules and administrative controls', 1),
    ('Front Desk', 'Receptionist role for customer booking, check-in, check-out, and transfers', 1),
    ('Housekeeping', 'Room cleaning, maintenance status updates, and room inspections', 1),
    ('Accountant', 'Finance, payments, cashier transactions, banking, and revenue reports', 1),
    ('Manager', 'Operational oversight, bookings, room statuses, and operational reports', 1)
) AS source (RoleName, Description, IsSystemRole)
ON target.RoleName = source.RoleName
WHEN MATCHED THEN
    UPDATE SET target.Description = source.Description, target.IsSystemRole = source.IsSystemRole
WHEN NOT MATCHED THEN
    INSERT (RoleName, Description, IsSystemRole)
    VALUES (source.RoleName, source.Description, source.IsSystemRole);
GO

-- ====================================================================================================
-- SEED DEFAULT ROLE-PERMISSION MAPPINGS
-- ====================================================================================================

-- 1. Admin gets ALL permissions
INSERT INTO dbo.TblRolePermission (RoleId, PermissionId)
SELECT r.RoleId, p.PermissionId
FROM dbo.TblRole r
CROSS JOIN dbo.TblPermission p
WHERE r.RoleName = 'Admin'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.TblRolePermission rp
      WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
  );

-- 2. Front Desk
INSERT INTO dbo.TblRolePermission (RoleId, PermissionId)
SELECT r.RoleId, p.PermissionId
FROM dbo.TblRole r
JOIN dbo.TblPermission p ON p.PermissionKey IN (
    'Dashboard.View',
    'Customer.View', 'Customer.Create', 'Customer.Edit',
    'Room.View', 'RoomStatus.View',
    'RoomPrice.View',
    'Service.View',
    'Booking.View', 'Booking.Create', 'Booking.Edit', 'Booking.Cancel',
    'Booking.CheckIn', 'Booking.CheckOut', 'RoomTransfer.Manage',
    'Payment.View'
)
WHERE r.RoleName = 'Front Desk'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.TblRolePermission rp
      WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
  );

-- 3. Housekeeping
INSERT INTO dbo.TblRolePermission (RoleId, PermissionId)
SELECT r.RoleId, p.PermissionId
FROM dbo.TblRole r
JOIN dbo.TblPermission p ON p.PermissionKey IN (
    'Dashboard.View',
    'Room.View',
    'RoomStatus.View',
    'RoomStatus.Update'
)
WHERE r.RoleName = 'Housekeeping'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.TblRolePermission rp
      WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
  );

-- 4. Accountant / Cashier
INSERT INTO dbo.TblRolePermission (RoleId, PermissionId)
SELECT r.RoleId, p.PermissionId
FROM dbo.TblRole r
JOIN dbo.TblPermission p ON p.PermissionKey IN (
    'Dashboard.View',
    'Customer.View',
    'Booking.View',
    'Payment.View', 'Payment.Create', 'Payment.Refund',
    'Banking.Manage',
    'Report.View', 'Report.Financial'
)
WHERE r.RoleName = 'Accountant'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.TblRolePermission rp
      WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
  );

-- 5. Manager
INSERT INTO dbo.TblRolePermission (RoleId, PermissionId)
SELECT r.RoleId, p.PermissionId
FROM dbo.TblRole r
JOIN dbo.TblPermission p ON p.PermissionKey IN (
    'Dashboard.View',
    'Customer.View', 'Customer.Create', 'Customer.Edit',
    'Room.View', 'RoomStatus.View', 'RoomStatus.Update',
    'RoomPrice.View',
    'Service.View', 'Service.Manage',
    'Booking.View', 'Booking.Create', 'Booking.Edit', 'Booking.Cancel',
    'Booking.CheckIn', 'Booking.CheckOut', 'RoomTransfer.Manage',
    'Payment.View',
    'Report.View'
)
WHERE r.RoleName = 'Manager'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.TblRolePermission rp
      WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
  );
GO
