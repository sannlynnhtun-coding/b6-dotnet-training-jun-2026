using Hotelbooking.Database.Context;
using HotelBookingMvc.Web.Hubs;
using HotelBookingMvc.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC with Antiforgery & model validation
builder.Services.AddControllersWithViews(options =>
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login/Index";          // Login page path
        options.AccessDeniedPath = "/Account/AccessDenied"; // Access denied path
        options.LogoutPath = "/Account/Logout";        // Logout path
        options.ExpireTimeSpan = TimeSpan.FromHours(8); // Cookie expiry time
        options.SlidingExpiration = true;              // Auto-refresh expiry
        options.Cookie.HttpOnly = true;                // Prevent XSS
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // HTTPS only
        options.Cookie.SameSite = SameSiteMode.Strict; // CSRF protection
    }));
 

// Database Context
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? builder.Configuration.GetConnectionString("DbConnection")
        ?? "Server=.;Database=HotelBookingDB;User Id=sa;Password=YOUR_PASSWORD_HERE;TrustServerCertificate=True;"));

// SignalR
builder.Services.AddSignalR();

// â”€â”€â”€ Hotel Business Services â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
builder.Services.AddScoped<Customer_Service>();
builder.Services.AddScoped<RoomType_Service>();
builder.Services.AddScoped<Room_Service>();
builder.Services.AddScoped<Service_Service>();
builder.Services.AddScoped<Booking_Service>();
builder.Services.AddScoped<Payment_Service>();
builder.Services.AddScoped<CheckIn_Service>();
builder.Services.AddScoped<CheckOut_Service>();
builder.Services.AddScoped<Dashboard_Service>();
builder.Services.AddScoped<Report_Service>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<Floor_Service>();
builder.Services.AddScoped<RoomStatus_Service>();
builder.Services.AddScoped<RoomPrice_service>();
builder.Services.AddScoped<ExtraBedPrice_Service>();
builder.Services.AddScoped<Banking_Service>();
builder.Services.AddScoped<RoomTransfer_Service>();
builder.Services.AddScoped<GuestRequest_Service>();
// â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

var app = builder.Build();

// Error handling
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Permissions policy to allow unload (suppress Chrome DevTools violation)
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("Permissions-Policy", "unload=*");
    await next();
});

app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// â”€â”€â”€ TEMPORARY DEV MODE â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
// Authentication & Authorization have been removed for rebuild.
// All routes are currently open. DO NOT deploy this to production.
// Rebuild authentication before going live.
// â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

// MVC default route â€“ goes directly to Dashboard for development
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

// SignalR Hub
app.MapHub<HotelHub>("/hotelHub");

app.Run();
