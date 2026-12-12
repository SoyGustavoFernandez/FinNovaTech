using FinNovaTech.Auth.Application.Interfaces;
using FinNovaTech.Auth.Domain.Entities;
using FinNovaTech.Auth.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace FinNovaTech.Auth.Test
{
    public class TokenServiceTests
    {
        [Fact]
        public void GenerateToken_IncludesSubjectRoleIssuerAndExpiration()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:SecretKey"] = "clave-solo-para-pruebas-0123456789abcdef",
                ["JwtSettings:Issuer"] = "issuer-test",
                ["JwtSettings:Audience"] = "audience-test",
                ["JwtSettings:TokenExpirationMinutes"] = "30"
            }).Build();

            var token = new JwtService(configuration).GenerateToken(new User { Email = "demo@example.test", Role = "User" });
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

            Assert.Equal("demo@example.test", jwt.Subject);
            Assert.Equal("issuer-test", jwt.Issuer);
            Assert.Contains("audience-test", jwt.Audiences);
            Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "User");
            Assert.InRange(jwt.ValidTo, DateTime.UtcNow.AddMinutes(29), DateTime.UtcNow.AddMinutes(31));
        }

        [Fact]
        public async Task GenerateRefreshToken_PersistsTokenForUser()
        {
            var repository = new Mock<IRefreshTokenRepository>();
            var service = new AuthServices(repository.Object);

            var first = await service.GenerateRefreshToken(5);
            var second = await service.GenerateRefreshToken(5);

            Assert.Equal(5, first.AuthUserId);
            Assert.NotEqual(first.Token, second.Token);
            Assert.True(first.Expiration > DateTime.UtcNow.AddDays(6));
            repository.Verify(r => r.AddAsync(It.IsAny<RefreshToken>()), Times.Exactly(2));
        }
    }
}
