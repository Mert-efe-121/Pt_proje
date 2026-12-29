using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.FileProviders;
using MvcProjem.Services;

var builder = WebApplication.CreateBuilder(args);
var applicationStartedAt = DateTimeOffset.UtcNow;

builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromHours(2);
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Hesap/Giris";
        options.AccessDeniedPath = "/Hesap/Giris";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = async context =>
        {
            if (context.Properties.IssuedUtc is not DateTimeOffset issuedAt ||
                issuedAt < applicationStartedAt)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            if (context.Principal?.IsInRole(AccountService.AdminRole) == true)
            {
                var username = context.Principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                var configuredAdminUsername = builder.Configuration["Admin:Username"];
                var email = context.Principal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
                var accountSource = context.Principal.FindFirst("account_source")?.Value;
                var isConfiguredAdmin = accountSource == "admin" &&
                    !string.IsNullOrWhiteSpace(configuredAdminUsername) &&
                    string.Equals(username, configuredAdminUsername, StringComparison.Ordinal) &&
                    string.Equals(email, configuredAdminUsername, StringComparison.Ordinal);
                var accounts = context.HttpContext.RequestServices.GetRequiredService<AccountService>();
                var isActiveAdmin = accountSource switch
                {
                    "admin" => username is not null && accounts.HasAdministratorAccount(username),
                    "customer" => email is not null && accounts.IsCustomerAdministrator(email),
                    _ => false
                };
                if (!isConfiguredAdmin && !isActiveAdmin)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<StoreService>();
builder.Services.AddSingleton<AccountService>();
builder.Services.AddSingleton<AdminAuditService>();
builder.Services.AddHostedService<StoreMaintenanceService>();

var app = builder.Build();
var productImagesPath = Path.Combine(
    builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot"),
    "uploads", "products");
Directory.CreateDirectory(productImagesPath);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(productImagesPath),
    RequestPath = "/uploads/products"
});
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
