using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MvcProjem.Models;
using MvcProjem.Services;

namespace MvcProjem.Controllers;

public class HesapController(
    AccountService accounts,
    AdminAuditService audit,
    StoreService store,
    IConfiguration configuration) : Controller
{
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [Authorize, HttpGet]
    public IActionResult Profil() => View(BuildProfileViewModel());

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ProfilBilgileri(ProfileDetailsUpdateViewModel model)
    {
        var currentEmail = EditableCustomerEmail();
        if (currentEmail is null)
            return Forbid();
        if (!ModelState.IsValid)
            return View(nameof(Profil), BuildProfileViewModel(model.FullName, model.Email));

        var result = accounts.UpdateCustomerProfile(
            currentEmail, model.FullName, model.Email, model.CurrentPassword, null,
            store.UpdateCustomerEmail, out var updatedAccount);
        if (result != AccountService.ProfileUpdateResult.Updated)
        {
            if (await HandleMissingProfileAccount(result))
                return RedirectToAction(nameof(Giris));
            AddProfileUpdateError(result, nameof(model.FullName));
            return View(nameof(Profil), BuildProfileViewModel(model.FullName, model.Email));
        }

        await SignInAsync(updatedAccount!.Email, updatedAccount.Email, updatedAccount.FullName, updatedAccount.Role);
        TempData["Success"] = "Hesap bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreGuncelle(ChangePasswordViewModel model)
    {
        var currentEmail = EditableCustomerEmail();
        if (currentEmail is null)
            return Forbid();
        if (!ModelState.IsValid)
            return View(nameof(Profil), BuildProfileViewModel());

        var fullName = User.Identity?.Name ?? "";
        var result = accounts.UpdateCustomerProfile(
            currentEmail, fullName, currentEmail, model.CurrentPasswordForChange, model.NewPassword,
            store.UpdateCustomerEmail, out var updatedAccount);
        if (result != AccountService.ProfileUpdateResult.Updated)
        {
            if (await HandleMissingProfileAccount(result))
                return RedirectToAction(nameof(Giris));
            AddProfileUpdateError(result, nameof(model.NewPassword));
            return View(nameof(Profil), BuildProfileViewModel());
        }

        await SignInAsync(updatedAccount!.Email, updatedAccount.Email, updatedAccount.FullName, updatedAccount.Role);
        TempData["Success"] = "Şifreniz güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(LoginViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var account = accounts.Validate(model.Username, model.Password);
        if (account is not null)
        {
            await SignInAsync(account.Email, account.Email, account.FullName, account.Role);
            if (account.Role == AccountService.AdminRole)
                return RedirectToAction("Index", "Admin");
            return LocalRedirect(ValidReturnUrl(returnUrl) ?? Url.Action("Index", "Home")!);
        }

        if (TryAuthenticateAdmin(model.Username, model.Password, out var adminUsername, out var adminFullName))
        {
            audit.Record(adminUsername, "admin_login");
            await SignInAsync(adminUsername, adminUsername, adminFullName, AccountService.AdminRole, isAdminAccount: true);
            return RedirectToAction("Index", "Admin");
        }

        ModelState.AddModelError("", "Kullanıcı adı veya şifre hatalı.");
        return View(model);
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

    private ProfileViewModel BuildProfileViewModel(string? fullName = null, string? email = null)
    {
        var isAdmin = User.IsInRole(AccountService.AdminRole);
        var accountEmail = User.FindFirstValue(ClaimTypes.Email) ?? "";
        return new ProfileViewModel
        {
            FullName = fullName ?? User.Identity?.Name ?? "",
            Email = email ?? accountEmail,
            Identifier = isAdmin ? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "" : accountEmail,
            IsAdmin = isAdmin,
            CanEdit = User.FindFirstValue("account_source") == "customer"
        };
    }

    private string? EditableCustomerEmail()
    {
        if (User.FindFirstValue("account_source") != "customer")
            return null;
        var email = User.FindFirstValue(ClaimTypes.Email);
        return string.IsNullOrWhiteSpace(email) ? null : email;
    }

    private async Task<bool> HandleMissingProfileAccount(AccountService.ProfileUpdateResult result)
    {
        if (result != AccountService.ProfileUpdateResult.AccountNotFound)
            return false;

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return true;
    }

    private void AddProfileUpdateError(AccountService.ProfileUpdateResult result, string conflictField)
    {
        switch (result)
        {
            case AccountService.ProfileUpdateResult.InvalidProfile:
                ModelState.AddModelError("", "Ad soyad ve e-posta bilgilerini kontrol edin.");
                break;
            case AccountService.ProfileUpdateResult.InvalidCurrentPassword:
                var passwordField = conflictField == nameof(ChangePasswordViewModel.NewPassword)
                    ? nameof(ChangePasswordViewModel.CurrentPasswordForChange)
                    : nameof(ProfileDetailsUpdateViewModel.CurrentPassword);
                ModelState.AddModelError(passwordField, "Mevcut şifre hatalı.");
                break;
            case AccountService.ProfileUpdateResult.EmailAlreadyInUse:
                ModelState.AddModelError(nameof(ProfileDetailsUpdateViewModel.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");
                break;
            case AccountService.ProfileUpdateResult.LoginAlreadyInUse:
                var message = conflictField == nameof(ChangePasswordViewModel.NewPassword)
                    ? "Bu şifre, aynı ad soyadla başka bir hesapta kullanılıyor."
                    : "Bu ad soyad ve şifre başka bir hesapta kullanılıyor.";
                ModelState.AddModelError(conflictField, message);
                break;
        }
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
