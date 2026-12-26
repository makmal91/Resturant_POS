using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using POSSystem.Application.Ai.Interfaces;
using POSSystem.Application.Ai.Options;

namespace POSSystem.API.Services;

public sealed class DataProtectionSecretProtector : ISecretProtector
{
    private readonly IDataProtector _protector;

    public DataProtectionSecretProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("AkhsoftPos.Ai.ApiKey.v1");
    }

    public string Protect(string plainText) => _protector.Protect(plainText);

    public string? Unprotect(string protectedText)
    {
        try
        {
            return _protector.Unprotect(protectedText);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    /// <summary>
    /// Keys live outside the publish folder so a redeploy does not make the stored API key unreadable.
    /// On Windows they are also encrypted for this machine.
    /// </summary>
    public static void AddKeyStorage(IServiceCollection services, IConfiguration configuration, string contentRoot)
    {
        var configured = configuration[$"{AiOptions.SectionName}:{nameof(AiOptions.KeyDirectory)}"];
        var directory = !string.IsNullOrWhiteSpace(configured)
            ? Path.GetFullPath(configured, contentRoot)
            : OperatingSystem.IsWindows()
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "AKHSOFT", "POS", "keys")
                : Path.Combine(contentRoot, "keys");

        var builder = services.AddDataProtection()
            .SetApplicationName("AkhsoftPos")
            .PersistKeysToFileSystem(new DirectoryInfo(directory));

        if (OperatingSystem.IsWindows())
            builder.ProtectKeysWithDpapi(protectToLocalMachine: true);
    }
}
