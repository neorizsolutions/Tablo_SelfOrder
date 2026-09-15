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
                // Decryption failed (e.g. data protection keys were wiped).
                // MUST NOT return ciphertext because downstream services expect plaintext.
                return null;
            }
        }
    }
}
