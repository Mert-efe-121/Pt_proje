using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MvcProjem.Models;
using MvcProjem.Services;

namespace MvcProjem.Controllers;

public class HesapController(
    AccountService accounts,
    AdminAuditService audit,
    IConfiguration configuration) : Controller
{
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(LoginViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        if (TryAuthenticateAdmin(model.Username, model.Password, out var adminUsername, out var adminFullName))
        {
            audit.Record(adminUsername, "admin_login");
            await SignInAsync(adminUsername, adminUsername, adminFullName, AccountService.AdminRole, isAdminAccount: true);
            return RedirectToAction("Index", "Admin");
        }

        var account = accounts.Validate(model.Username, model.Password);
        if (account is null)
        {
            ModelState.AddModelError("", "Kullanıcı adı veya şifre hatalı.");
            return View(model);
        }
        await SignInAsync(account.Email, account.Email, account.FullName, account.Role);
        if (account.Role == AccountService.AdminRole)
            return RedirectToAction("Index", "Admin");
        return LocalRedirect(ValidReturnUrl(returnUrl) ?? Url.Action("Index", "Home")!);
    }

    [HttpGet]
    public IActionResult Kayit() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);
        if (!accounts.Register(model.Email, model.FullName, model.Password))
        {
            ModelState.AddModelError("", "Bu e-posta adresi zaten kayıtlı veya aynı ad soyad ve şifreyle hesap mevcut.");
            return View(model);
        }
        await SignInAsync(model.Email.Trim(), model.Email.Trim(), model.FullName.Trim(), AccountService.CustomerRole);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AdminGiris() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AdminGiris(AdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);
        if (!TryAuthenticateAdmin(model.Username, model.Password, out var signedInUsername, out var fullName))
        {
            var username = configuration["Admin:Username"];
            var password = configuration["Admin:Password"];
            ModelState.AddModelError("",
                string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)
                    ? "Yönetici girişi yapılandırılmamış. Admin__Username ve Admin__Password ortam değişkenlerini tanımlayın."
                    : "Yönetici adı veya şifre hatalı.");
            return View(model);
        }

        audit.Record(signedInUsername, "admin_login");
        await SignInAsync(signedInUsername, signedInUsername, fullName, AccountService.AdminRole, isAdminAccount: true);
        return RedirectToAction("Index", "Admin");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private Task SignInAsync(string username, string email, string name, string role, bool isAdminAccount = false)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, username),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role),
            new Claim("account_source", isAdminAccount ? "admin" : "customer")
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private bool TryAuthenticateAdmin(string username, string password, out string signedInUsername, out string fullName)
    {
        var administrator = accounts.ValidateAdmin(username, password);
        var configuredUsername = configuration["Admin:Username"];
        var configuredPassword = configuration["Admin:Password"];
        var isConfiguredAdmin = !string.IsNullOrWhiteSpace(configuredUsername) &&
                                !string.IsNullOrWhiteSpace(configuredPassword) &&
                                string.Equals(username, configuredUsername, StringComparison.Ordinal) &&
                                string.Equals(password, configuredPassword, StringComparison.Ordinal);
        if (administrator is null && !isConfiguredAdmin)
        {
            signedInUsername = "";
            fullName = "";
            return false;
        }

        signedInUsername = administrator?.Username ?? configuredUsername!;
        fullName = administrator?.FullName ?? "Yönetici";
        return true;
    }

    private string? ValidReturnUrl(string? url) => Url.IsLocalUrl(url) ? url : null;
}
