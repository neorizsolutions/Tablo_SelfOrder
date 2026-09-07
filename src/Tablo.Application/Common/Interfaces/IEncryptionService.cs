using System;

namespace Tablo.Application.Common.Interfaces
{
    public interface IEncryptionService
    {
        string? Encrypt(string? plainText);
        string? Decrypt(string? cipherText);
    }
}
