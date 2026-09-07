using Microsoft.AspNetCore.DataProtection;
using Tablo.Application.Common.Interfaces;

namespace Tablo.Infrastructure.Services
{
    public class DataProtectionEncryptionService : IEncryptionService
    {
        private readonly IDataProtector _protector;

        public DataProtectionEncryptionService(IDataProtectionProvider dataProtectionProvider)
        {
            _protector = dataProtectionProvider.CreateProtector("Tablo.PaymentSecrets");
        }

        public string? Encrypt(string? plainText)
        {
            if (string.IsNullOrEmpty(plainText))
            {
                return plainText;
            }

            return _protector.Protect(plainText);
        }

        public string? Decrypt(string? cipherText)
        {
            if (string.IsNullOrEmpty(cipherText))
            {
                return cipherText;
            }

            try
            {
                return _protector.Unprotect(cipherText);
            }
            catch
            {
                return cipherText; // Fallback in case it's not encrypted (e.g. migration from plaintext)
            }
        }
    }
}
