-- =====================================================================
-- KS7 Hotel Booking Management System
-- Database Migration: Workflow Updates (Tasks 1, 2, 3, 4)
-- Safe, Idempotent Migration Script
-- =====================================================================

USE [HotelBookingDB];
GO

-- 1. TASK 1: Customer Account Status
IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblCustomer') AND name = 'IsActive'
)
BEGIN
    ALTER TABLE [TblCustomer] ADD [IsActive] BIT NOT NULL CONSTRAINT [DF_TblCustomer_IsActive] DEFAULT 1;
    PRINT 'Added IsActive to TblCustomer';
END
GO

-- 2. TASK 2: Dynamic Additional Services & Custom Service Names
IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingService') AND name = 'CustomServiceName'
)
BEGIN
    ALTER TABLE [TblBookingService] ADD [CustomServiceName] NVARCHAR(150) NULL;
    PRINT 'Added CustomServiceName to TblBookingService';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingService') AND name = 'Notes'
)
BEGIN
    ALTER TABLE [TblBookingService] ADD [Notes] NVARCHAR(500) NULL;
    PRINT 'Added Notes to TblBookingService';
END
GO

-- Make ServiceId nullable in TblBookingService so custom service entries can be saved
IF EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingService') AND name = 'ServiceId' AND is_nullable = 0
)
BEGIN
    -- Check if foreign key exists and alter column
    ALTER TABLE [TblBookingService] ALTER COLUMN [ServiceId] INT NULL;
    PRINT 'Altered ServiceId in TblBookingService to NULL';
END
GO

-- 3. TASK 2: Printable Service Tokens Table
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'TblServiceToken')
BEGIN
    CREATE TABLE [TblServiceToken] (
        [ServiceTokenId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [BookingId] INT NOT NULL,
        [BookingServiceId] INT NOT NULL,
        [TokenNumber] NVARCHAR(50) NOT NULL,
        [ServiceName] NVARCHAR(150) NOT NULL,
        [UnitNumber] INT NOT NULL,
        [TotalUnits] INT NOT NULL,
        [Status] NVARCHAR(50) NOT NULL CONSTRAINT [DF_TblServiceToken_Status] DEFAULT 'Issued',
        [IssuedDate] DATETIME NOT NULL CONSTRAINT [DF_TblServiceToken_IssuedDate] DEFAULT GETDATE(),
        [IssuedBy] NVARCHAR(100) NULL,
        [Remarks] NVARCHAR(500) NULL,
        CONSTRAINT [FK_TblServiceToken_TblBooking] FOREIGN KEY ([BookingId]) REFERENCES [TblBooking]([BookingId]) ON DELETE CASCADE,
        CONSTRAINT [FK_TblServiceToken_TblBookingService] FOREIGN KEY ([BookingServiceId]) REFERENCES [TblBookingService]([BookingServiceId])
    );

    CREATE UNIQUE INDEX [UX_TblServiceToken_TokenNumber] ON [TblServiceToken]([TokenNumber]);
    CREATE INDEX [IX_TblServiceToken_BookingId] ON [TblServiceToken]([BookingId]);
    PRINT 'Created TblServiceToken table';
END
GO

-- 4. TASK 4: Early Check-in and Late Check-out Adjustments
IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'StandardCheckInDateTime'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [StandardCheckInDateTime] DATETIME NULL;
    PRINT 'Added StandardCheckInDateTime to TblBookingDetail';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'ActualCheckInDateTime'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [ActualCheckInDateTime] DATETIME NULL;
    PRINT 'Added ActualCheckInDateTime to TblBookingDetail';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'EarlyCheckInMinutes'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [EarlyCheckInMinutes] INT NULL;
    PRINT 'Added EarlyCheckInMinutes to TblBookingDetail';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'EarlyCheckInCharge'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [EarlyCheckInCharge] DECIMAL(18,2) NOT NULL CONSTRAINT [DF_TblBookingDetail_EarlyCheckInCharge] DEFAULT 0;
    PRINT 'Added EarlyCheckInCharge to TblBookingDetail';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'EarlyCheckInRemarks'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [EarlyCheckInRemarks] NVARCHAR(500) NULL;
    PRINT 'Added EarlyCheckInRemarks to TblBookingDetail';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'StandardCheckOutDateTime'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [StandardCheckOutDateTime] DATETIME NULL;
    PRINT 'Added StandardCheckOutDateTime to TblBookingDetail';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'ActualCheckOutDateTime'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [ActualCheckOutDateTime] DATETIME NULL;
    PRINT 'Added ActualCheckOutDateTime to TblBookingDetail';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'LateCheckOutMinutes'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [LateCheckOutMinutes] INT NULL;
    PRINT 'Added LateCheckOutMinutes to TblBookingDetail';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'LateCheckOutCharge'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [LateCheckOutCharge] DECIMAL(18,2) NOT NULL CONSTRAINT [DF_TblBookingDetail_LateCheckOutCharge] DEFAULT 0;
    PRINT 'Added LateCheckOutCharge to TblBookingDetail';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns 
    WHERE object_id = OBJECT_ID('TblBookingDetail') AND name = 'LateCheckOutRemarks'
)
BEGIN
    ALTER TABLE [TblBookingDetail] ADD [LateCheckOutRemarks] NVARCHAR(500) NULL;
    PRINT 'Added LateCheckOutRemarks to TblBookingDetail';
END
GO

