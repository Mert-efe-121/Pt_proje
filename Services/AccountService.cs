using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using MvcProjem.Models;
using System.Text.Json;

namespace MvcProjem.Services;

public sealed class AccountService
{
    public const string CustomerRole = "Customer";
    public const string AdminRole = "Admin";

    private readonly object gate = new();
    private readonly Dictionary<string, CustomerAccount> accounts = new(StringComparer.OrdinalIgnoreCase);
    private readonly PasswordHasher<CustomerAccount> passwordHasher = new();
    private readonly Dictionary<string, AdminAccount> administrators = new(StringComparer.OrdinalIgnoreCase);
    private readonly PasswordHasher<AdminAccount> adminPasswordHasher = new();
    private readonly string accountsFile;
    private readonly string administratorsFile;

    public AccountService(IWebHostEnvironment environment)
    {
        accountsFile = Path.Combine(environment.ContentRootPath, "App_Data", "accounts.json");
        administratorsFile = Path.Combine(environment.ContentRootPath, "App_Data", "admin-accounts.json");
        if (File.Exists(accountsFile))
        {
            foreach (var account in JsonSerializer.Deserialize<List<CustomerAccount>>(File.ReadAllText(accountsFile)) ?? [])
            {
                accounts[account.Email] = account;
                account.Username = account.FullName;
            }
        }
        if (File.Exists(administratorsFile))
        {
            foreach (var administrator in JsonSerializer.Deserialize<List<AdminAccount>>(File.ReadAllText(administratorsFile)) ?? [])
                administrators[administrator.Username] = administrator;
        }
    }

    public bool Register(string email, string fullName, string password)
    {
        var account = new CustomerAccount(email.Trim(), fullName.Trim())
        {
            Username = fullName.Trim()
        };
        account.PasswordHash = passwordHasher.HashPassword(account, password);
        lock (gate)
        {
            if (accounts.ContainsKey(account.Email) ||
                accounts.Values.Any(existing =>
                    string.Equals(existing.FullName, account.FullName, StringComparison.OrdinalIgnoreCase) &&
                    passwordHasher.VerifyHashedPassword(existing, existing.PasswordHash, password) !=
                    PasswordVerificationResult.Failed))
                return false;
            accounts.Add(account.Email, account);
            try
            {
                SaveAccounts();
            }
            catch
            {
                accounts.Remove(account.Email);
                throw;
            }
            return true;
        }
    }

    public CustomerAccount? Validate(string username, string password)
    {
        lock (gate)
        {
            CustomerAccount? matchedAccount = null;
            foreach (var account in accounts.Values)
            {
                if (!string.Equals(account.FullName, username.Trim(), StringComparison.OrdinalIgnoreCase) ||
                    passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password) ==
                    PasswordVerificationResult.Failed)
                    continue;

                if (matchedAccount is not null)
                    return null;
                matchedAccount = account;
            }
            return matchedAccount;
        }
    }

    public IReadOnlyList<CustomerSummary> GetCustomers()
    {
        lock (gate)
            return accounts.Values.OrderBy(account => account.FullName)
                .Select(account => new CustomerSummary(account.Username, account.Email, account.FullName, account.CreatedAt, account.Role))
                .ToList();
    }

    public bool SetCustomerRole(string email, string role)
    {
        if (string.IsNullOrWhiteSpace(email) || role is not (CustomerRole or AdminRole))
            return false;

        lock (gate)
        {
            if (!accounts.TryGetValue(email.Trim(), out var account))
                return false;

            var previousRole = account.Role;
            account.Role = role;
            try
            {
                SaveAccounts();
            }
            catch
            {
                account.Role = previousRole;
                throw;
            }
            return true;
        }
    }

    public ProfileUpdateResult UpdateCustomerProfile(
        string currentEmail,
        string fullName,
        string email,
        string currentPassword,
        string? newPassword,
        Action<string, string> updateRelatedRecords,
        out CustomerAccount? updatedAccount)
    {
        updatedAccount = null;
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            return ProfileUpdateResult.InvalidProfile;

        fullName = fullName.Trim();
        email = email.Trim();
        lock (gate)
        {
            if (!accounts.TryGetValue(currentEmail.Trim(), out var account))
                return ProfileUpdateResult.AccountNotFound;
            if (passwordHasher.VerifyHashedPassword(account, account.PasswordHash, currentPassword) ==
                PasswordVerificationResult.Failed)
                return ProfileUpdateResult.InvalidCurrentPassword;
            if (accounts.TryGetValue(email, out var existingAccount) && !ReferenceEquals(existingAccount, account))
                return ProfileUpdateResult.EmailAlreadyInUse;

            var passwordForUniqueness = string.IsNullOrEmpty(newPassword) ? currentPassword : newPassword;
            if (accounts.Values.Any(existing =>
                    !ReferenceEquals(existing, account) &&
                    string.Equals(existing.FullName, fullName, StringComparison.OrdinalIgnoreCase) &&
                    passwordHasher.VerifyHashedPassword(existing, existing.PasswordHash, passwordForUniqueness) !=
                    PasswordVerificationResult.Failed))
                return ProfileUpdateResult.LoginAlreadyInUse;

            var previousEmail = account.Email;
            var previousFullName = account.FullName;
            var previousUsername = account.Username;
            var previousPasswordHash = account.PasswordHash;
            var emailChanged = !string.Equals(previousEmail, email, StringComparison.Ordinal);

            if (emailChanged)
                accounts.Remove(previousEmail);
            account.Email = email;
            account.FullName = fullName;
            account.Username = fullName;
            if (!string.IsNullOrEmpty(newPassword))
                account.PasswordHash = passwordHasher.HashPassword(account, newPassword);
            accounts[email] = account;

            try
            {
                SaveAccounts();
                if (emailChanged)
                    updateRelatedRecords(previousEmail, email);
            }
            catch (Exception updateError)
            {
                accounts.Remove(email);
                account.Email = previousEmail;
                account.FullName = previousFullName;
                account.Username = previousUsername;
                account.PasswordHash = previousPasswordHash;
                accounts[previousEmail] = account;
                try
                {
                    SaveAccounts();
                }
                catch (Exception rollbackError)
                {
                    throw new AggregateException("Profil güncellemesi geri alınamadı.", updateError, rollbackError);
                }
                throw;
            }

            updatedAccount = account;
            return ProfileUpdateResult.Updated;
        }
    }

    public bool IsCustomerAdministrator(string email)
    {
        lock (gate)
            return accounts.TryGetValue(email.Trim(), out var account) && account.Role == AdminRole;
    }

    public bool HasAdministratorAccount(string username)
    {
        lock (gate)
            return administrators.ContainsKey(username.Trim());
    }

    private void SaveAccounts()
    {
        var directory = Path.GetDirectoryName(accountsFile)!;
        Directory.CreateDirectory(directory);
        var temporaryFile = accountsFile + ".tmp";
        File.WriteAllText(temporaryFile, JsonSerializer.Serialize(accounts.Values));
        File.Move(temporaryFile, accountsFile, true);
    }

    public IReadOnlyList<AdminSummary> GetAdministrators()
    {
        lock (gate)
            return administrators.Values.OrderBy(account => account.Username)
                .Select(account => new AdminSummary(account.Username, account.FullName, account.CreatedAt))
                .ToList();
    }

    public AdminAccount? ValidateAdmin(string username, string password)
    {
        lock (gate)
        {
            if (!administrators.TryGetValue(username.Trim(), out var account))
                return null;
            return adminPasswordHasher.VerifyHashedPassword(account, account.PasswordHash, password) ==
                   PasswordVerificationResult.Failed ? null : account;
        }
    }

    public bool CreateAdmin(string username, string fullName, string password)
    {
        var administrator = new AdminAccount(username.Trim(), fullName.Trim());
        administrator.PasswordHash = adminPasswordHasher.HashPassword(administrator, password);
        lock (gate)
        {
            if (administrators.ContainsKey(administrator.Username))
                return false;
            administrators.Add(administrator.Username, administrator);
            try
            {
                var directory = Path.GetDirectoryName(administratorsFile)!;
                Directory.CreateDirectory(directory);
                var temporaryFile = administratorsFile + ".tmp";
                File.WriteAllText(temporaryFile, JsonSerializer.Serialize(administrators.Values));
                File.Move(temporaryFile, administratorsFile, true);
            }
            catch
            {
                administrators.Remove(administrator.Username);
                throw;
            }
            return true;
        }
    }

    public sealed class CustomerAccount(string email, string fullName)
    {
        public string Email { get; set; } = email;
        public string FullName { get; set; } = fullName;
        public string PasswordHash { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Role { get; set; } = CustomerRole;
        public string Username { get; set; } = "";
    }

    public sealed class AdminAccount(string username, string fullName)
    {
        public string Username { get; } = username;
        public string FullName { get; } = fullName;
        public string PasswordHash { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public sealed record CustomerSummary(string Username, string Email, string FullName, DateTime CreatedAt, string Role);
    public sealed record AdminSummary(string Username, string FullName, DateTime CreatedAt);

    public enum ProfileUpdateResult
    {
        Updated,
        AccountNotFound,
        InvalidProfile,
        InvalidCurrentPassword,
        EmailAlreadyInUse,
        LoginAlreadyInUse
    }
}
