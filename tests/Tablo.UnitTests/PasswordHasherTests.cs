using FluentAssertions;
using Tablo.Infrastructure.Services;
using Xunit;

namespace Tablo.UnitTests
{
    public class PasswordHasherTests
    {
        private readonly PasswordHasher _hasher;

        public PasswordHasherTests()
        {
            _hasher = new PasswordHasher();
        }

        [Fact]
        public void HashPassword_ShouldGenerateSecureHash()
        {
            // Arrange
            var password = "SuperSecretPassword123!";

            // Act
            var hash = _hasher.HashPassword(password);

            // Assert
            hash.Should().NotBeNullOrWhiteSpace();
            hash.Should().Contain("."); // Separators for iterations, salt, and hash
            hash.Should().NotBe(password);
        }

        [Fact]
        public void VerifyPassword_ShouldReturnTrue_WhenPasswordMatches()
        {
            // Arrange
            var password = "SuperSecretPassword123!";
            var hash = _hasher.HashPassword(password);

            // Act
            var result = _hasher.VerifyPassword(password, hash);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public void VerifyPassword_ShouldReturnFalse_WhenPasswordDoesNotMatch()
        {
            // Arrange
            var password = "SuperSecretPassword123!";
            var wrongPassword = "WrongPassword123!";
            var hash = _hasher.HashPassword(password);

            // Act
            var result = _hasher.VerifyPassword(wrongPassword, hash);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public void VerifyPassword_ShouldReturnFalse_WhenHashIsMalformed()
        {
            // Arrange
            var password = "SuperSecretPassword123!";
            var malformedHash = "malformed_hash_without_separators";

            // Act
            var result = _hasher.VerifyPassword(password, malformedHash);

            // Assert
            result.Should().BeFalse();
        }
    }
}
