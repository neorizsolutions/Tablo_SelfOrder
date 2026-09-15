using System;
using FluentAssertions;
using Microsoft.AspNetCore.DataProtection;

using Tablo.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Tablo.UnitTests
{
    public class DataProtectionEncryptionServiceTests
    {
        [Fact]
        public void Encrypt_ShouldReturnOriginalPlaintext_WhenDecrypted()
        {
            // Arrange
            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            services.AddDataProtection();
            var serviceProvider = services.BuildServiceProvider();
            var provider = serviceProvider.GetService<IDataProtectionProvider>();
            
            var service = new DataProtectionEncryptionService(provider!);
            var plainText = "my_secret_api_key_123";

            // Act
            var cipherText = service.Encrypt(plainText);
            var decryptedText = service.Decrypt(cipherText);

            // Assert
            cipherText.Should().NotBe(plainText);
            decryptedText.Should().Be(plainText);
        }

        [Fact]
        public void Decrypt_ShouldReturnNull_WhenCipherTextIsCorrupted()
        {
            // Arrange
            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            services.AddDataProtection();
            var serviceProvider = services.BuildServiceProvider();
            var provider = serviceProvider.GetService<IDataProtectionProvider>();
            
            var service = new DataProtectionEncryptionService(provider!);
            
            var corruptedCipherText = "CfDJ8M-fake-invalid-ciphertext-1234567890";

            // Act
            var decryptedText = service.Decrypt(corruptedCipherText);

            // Assert
            decryptedText.Should().BeNull();
            decryptedText.Should().NotBe(corruptedCipherText);
        }

        [Fact]
        public void Encrypt_And_Decrypt_ShouldHandleNullAndEmpty()
        {
            // Arrange
            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            services.AddDataProtection();
            var serviceProvider = services.BuildServiceProvider();
            var provider = serviceProvider.GetService<IDataProtectionProvider>();
            
            var service = new DataProtectionEncryptionService(provider!);

            // Act & Assert
            service.Encrypt(null).Should().BeNull();
            service.Encrypt(string.Empty).Should().Be(string.Empty);
            
            service.Decrypt(null).Should().BeNull();
            service.Decrypt(string.Empty).Should().Be(string.Empty);
        }
    }
}
