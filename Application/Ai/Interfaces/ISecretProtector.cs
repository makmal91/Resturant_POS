namespace POSSystem.Application.Ai.Interfaces;

public interface ISecretProtector
{
    string Protect(string plainText);

    /// <summary>Returns null when the value cannot be decrypted on this server.</summary>
    string? Unprotect(string protectedText);
}
