using Hotelbooking.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace Hotelbooking.Database.Context;

public partial class AppDbContext
{
    // Security and RBAC Tables
    public virtual DbSet<TblUser> TblUsers { get; set; }
    public virtual DbSet<TblRole> TblRoles { get; set; }
    public virtual DbSet<TblPermission> TblPermissions { get; set; }
    public virtual DbSet<TblUserRole> TblUserRoles { get; set; }
    public virtual DbSet<TblRolePermission> TblRolePermissions { get; set; }
    public virtual DbSet<TblAuditLog> TblAuditLogs { get; set; }

    // Customer portal login accounts
    public virtual DbSet<TblCustomerAccount> TblCustomerAccounts { get; set; }

    // Printable service tokens
    public virtual DbSet<TblServiceToken> TblServiceTokens { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // 1. TblUser
        modelBuilder.Entity<TblUser>(entity =>
        {
            entity.HasKey(e => e.UserId);
            entity.ToTable("TblUser");
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email);
            entity.HasIndex(e => e.IsActive);

            entity.Property(e => e.Username).HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.FullName).HasMaxLength(150);
            entity.Property(e => e.Email).HasMaxLength(150).IsUnicode(false);
            entity.Property(e => e.Phone).HasMaxLength(50).IsUnicode(false);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.MustChangePassword).HasDefaultValue(false);
            entity.Property(e => e.FailedLoginAttempts).HasDefaultValue(0);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("(getdate())");
        });

        // 2. TblRole
        modelBuilder.Entity<TblRole>(entity =>
        {
            entity.HasKey(e => e.RoleId);
            entity.ToTable("TblRole");
            entity.HasIndex(e => e.RoleName).IsUnique();

            entity.Property(e => e.RoleName).HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.Description).HasMaxLength(300);
            entity.Property(e => e.IsSystemRole).HasDefaultValue(false);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("(getdate())");
        });

        // 3. TblPermission
        modelBuilder.Entity<TblPermission>(entity =>
        {
            entity.HasKey(e => e.PermissionId);
            entity.ToTable("TblPermission");
            entity.HasIndex(e => e.PermissionKey).IsUnique();
            entity.HasIndex(e => e.ModuleName);

            entity.Property(e => e.PermissionKey).HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.ModuleName).HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.Description).HasMaxLength(300);
        });

        // 4. TblUserRole
        modelBuilder.Entity<TblUserRole>(entity =>
        {
            entity.HasKey(e => e.UserRoleId);
            entity.ToTable("TblUserRole");
            entity.HasIndex(e => new { e.UserId, e.RoleId }).IsUnique();

            entity.Property(e => e.AssignedDate).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.User)
                .WithMany(p => p.TblUserRoles)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_TblUserRole_TblUser");

            entity.HasOne(d => d.Role)
                .WithMany(p => p.TblUserRoles)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_TblUserRole_TblRole");
        });

        // 5. TblRolePermission
        modelBuilder.Entity<TblRolePermission>(entity =>
        {
            entity.HasKey(e => e.RolePermissionId);
            entity.ToTable("TblRolePermission");
            entity.HasIndex(e => new { e.RoleId, e.PermissionId }).IsUnique();

            entity.HasOne(d => d.Role)
                .WithMany(p => p.TblRolePermissions)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_TblRolePermission_TblRole");

            entity.HasOne(d => d.Permission)
                .WithMany(p => p.TblRolePermissions)
                .HasForeignKey(d => d.PermissionId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_TblRolePermission_TblPermission");
        });

        // 6. TblAuditLog
        modelBuilder.Entity<TblAuditLog>(entity =>
        {
            entity.HasKey(e => e.AuditLogId);
            entity.ToTable("TblAuditLog");
            entity.HasIndex(e => e.TimestampUtc);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Action);
            entity.HasIndex(e => e.Module);

            entity.Property(e => e.Username).HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.Action).HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.Module).HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.IpAddress).HasMaxLength(50).IsUnicode(false);
            entity.Property(e => e.TimestampUtc).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.User)
                .WithMany(p => p.TblAuditLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_TblAuditLog_TblUser");
        });

        // 7. TblCustomerAccount
        modelBuilder.Entity<TblCustomerAccount>(entity =>
        {
            entity.HasKey(e => e.CustomerAccountId);
            entity.ToTable("TblCustomerAccount");

            entity.HasIndex(e => e.CustomerId).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();

            entity.Property(e => e.Email)
                  .HasMaxLength(150)
                  .IsUnicode(false);

            entity.Property(e => e.PasswordHash)
                  .HasMaxLength(500)
                  .IsUnicode(false);

            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.FailedLoginAttempts).HasDefaultValue(0);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("(getdate())");

            // One-to-one: TblCustomer <-> TblCustomerAccount
            entity.HasOne(e => e.Customer)
                  .WithOne(c => c.CustomerAccount)
                  .HasForeignKey<TblCustomerAccount>(e => e.CustomerId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("FK_TblCustomerAccount_TblCustomer");
        });

        // Task 1: TblCustomer extension mapping (IsActive status)
        modelBuilder.Entity<TblCustomer>(entity =>
        {
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        // Task 2: TblBookingService extension mapping (CustomServiceName & Notes)
        modelBuilder.Entity<TblBookingService>(entity =>
        {
            entity.Property(e => e.CustomServiceName)
                  .HasMaxLength(150);

            entity.Property(e => e.Notes)
                  .HasMaxLength(500);

            entity.HasOne(d => d.Service)
                  .WithMany(p => p.TblBookingServices)
                  .HasForeignKey(d => d.ServiceId)
                  .IsRequired(false)
                  .OnDelete(DeleteBehavior.ClientSetNull);
        });

        // Task 2: TblServiceToken mapping
        modelBuilder.Entity<TblServiceToken>(entity =>
        {
            entity.HasKey(e => e.ServiceTokenId);
            entity.ToTable("TblServiceToken");

            entity.HasIndex(e => e.TokenNumber).IsUnique();
            entity.HasIndex(e => e.BookingId);

            entity.Property(e => e.TokenNumber).HasMaxLength(50);
            entity.Property(e => e.ServiceName).HasMaxLength(150);
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Issued");
            entity.Property(e => e.IssuedDate).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IssuedBy).HasMaxLength(100);
            entity.Property(e => e.Remarks).HasMaxLength(500);

            entity.HasOne(d => d.Booking)
                  .WithMany(p => p.TblServiceTokens)
                  .HasForeignKey(d => d.BookingId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("FK_TblServiceToken_TblBooking");

            entity.HasOne(d => d.BookingService)
                  .WithMany(p => p.TblServiceTokens)
                  .HasForeignKey(d => d.BookingServiceId)
                  .OnDelete(DeleteBehavior.ClientSetNull)
                  .HasConstraintName("FK_TblServiceToken_TblBookingService");
        });

        // Task 4: TblBookingDetail extension mapping (Early Check-In / Late Check-Out)
        modelBuilder.Entity<TblBookingDetail>(entity =>
        {
            entity.Property(e => e.EarlyCheckInCharge)
                  .HasColumnType("decimal(18, 2)")
                  .HasDefaultValue(0m);

            entity.Property(e => e.LateCheckOutCharge)
                  .HasColumnType("decimal(18, 2)")
                  .HasDefaultValue(0m);

            entity.Property(e => e.EarlyCheckInRemarks)
                  .HasMaxLength(500);

            entity.Property(e => e.LateCheckOutRemarks)
                  .HasMaxLength(500);
        });

        // New columns added via ALTER TABLE — TblPayment voucher fields
        modelBuilder.Entity<TblPayment>(entity =>
        {
            entity.Property(e => e.VoucherImagePath)
                  .HasMaxLength(500)
                  .IsUnicode(false);

            entity.Property(e => e.VerifiedBy)
                  .HasMaxLength(150)
                  .IsUnicode(false);

            entity.Property(e => e.VerificationNotes)
                  .HasMaxLength(500)
                  .IsUnicode(false);
        });

        // New column added via ALTER TABLE — TblBanking QR image
        modelBuilder.Entity<TblBanking>(entity =>
        {
            entity.Property(e => e.QrImagePath)
                  .HasMaxLength(500)
                  .IsUnicode(false);
        });

        // BookingSource column added via ALTER TABLE — "Online" or "WalkIn"
        modelBuilder.Entity<TblBooking>(entity =>
        {
            entity.Property(e => e.BookingSource)
                  .HasMaxLength(20)
                  .IsUnicode(false)
                  .HasDefaultValue("WalkIn");
        });
    }
}
