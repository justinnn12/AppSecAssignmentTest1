//using AppSecAssignmentTest1.Model;
//using AppSecAssignmentTest1.Services;
//using Microsoft.AspNetCore.Identity;


//var builder = WebApplication.CreateBuilder(args);

//// Add services to the container.
//builder.Services.AddRazorPages();

//// Add HttpContextAccessor for audit logging
//builder.Services.AddHttpContextAccessor();

//// Add DbContext
//builder.Services.AddDbContext<AuthDbContext>();

//// Add AuditLogService
//builder.Services.AddScoped<AuditLogService>();

//// Add Google reCAPTCHA service + HttpClient factory
//builder.Services.AddHttpClient();
//builder.Services.AddScoped<GoogleReCaptchaService>();

//// Configure Identity with lockout settings
//builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
//{
//    // Lockout settings (Rate Limiting)
//    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromSeconds(30); // Lock for 5 minutes
//    options.Lockout.MaxFailedAccessAttempts = 3; // Lock after 3 failed attempts
//    options.Lockout.AllowedForNewUsers = true;

//    // Password settings (already in your Register model validation)
//    options.Password.RequireDigit = true;
//    options.Password.RequireLowercase = true;
//    options.Password.RequireUppercase = true;
//    options.Password.RequireNonAlphanumeric = true;
//    options.Password.RequiredLength = 12;
//})
//.AddEntityFrameworkStores<AuthDbContext>()
//.AddDefaultTokenProviders();

//// Session Configuration
//builder.Services.AddSession(options =>
//{
//    options.IdleTimeout = TimeSpan.FromMinutes(5); // Session timeout after 15 minutes of inactivity
//    options.Cookie.HttpOnly = true; // Prevent client-side JS access
//    options.Cookie.IsEssential = true;
//    options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // HTTPS only
//    options.Cookie.SameSite = SameSiteMode.Strict; // CSRF protection
//});

//// Cookie authentication settings
//builder.Services.ConfigureApplicationCookie(options =>
//{
//    options.LoginPath = "/Login";
//    options.AccessDeniedPath = "/Login";
//    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
//    options.SlidingExpiration = true; // Refresh cookie on activity
//    options.Cookie.HttpOnly = true;
//    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
//    options.Cookie.SameSite = SameSiteMode.Strict;
//});

//var app = builder.Build();

//// Configure the HTTP request pipeline.
//if (!app.Environment.IsDevelopment())
//{
//    app.UseExceptionHandler("/Error");
//    app.UseHsts();
//}

//app.UseHttpsRedirection();
//app.UseStaticFiles();

//app.UseRouting();

//app.UseAuthentication();
//app.UseSession(); // Must be after UseRouting and before UseAuthorization
//app.UseAuthorization();

//app.MapRazorPages();

//app.Run();

using AppSecAssignmentTest1.Model;
using AppSecAssignmentTest1.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// Add HttpContextAccessor for audit logging
builder.Services.AddHttpContextAccessor();

// Add DbContext
builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AuthConnectionString")));

// Add AuditLogService
builder.Services.AddScoped<AuditLogService>();

// Add Google reCAPTCHA service + HttpClient factory
builder.Services.AddHttpClient();
builder.Services.AddScoped<GoogleReCaptchaService>();

builder.Services.AddScoped<PasswordHistoryService>();

builder.Services.AddTransient<Microsoft.AspNetCore.Identity.UI.Services.IEmailSender, AppSecAssignmentTest1.Services.DevEmailSender>();
builder.Services.AddTransient<AppSecAssignmentTest1.Services.ISmsSender, AppSecAssignmentTest1.Services.DevSmsSender>(); // Temporary until real SMS service is configured

// Configure Identity with lockout settings
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    // Lockout settings (Rate Limiting)
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromSeconds(30); // example
    options.Lockout.MaxFailedAccessAttempts = 3;
    options.Lockout.AllowedForNewUsers = true;

    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 12;
})
.AddEntityFrameworkStores<AuthDbContext>()
.AddDefaultTokenProviders();

// Session Configuration
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(15);
    //options.IdleTimeout = TimeSpan.FromSeconds(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// Cookie authentication settings
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Login";
    options.AccessDeniedPath = "/Login";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(15);
    //options.ExpireTimeSpan = TimeSpan.FromSeconds(30);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // show full exception details when running locally
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Ensure status codes (404, 403, etc.) re-execute the Error page
app.UseStatusCodePagesWithReExecute("/Error/{0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseSession();
app.UseAuthorization();

app.MapRazorPages();

app.Run();