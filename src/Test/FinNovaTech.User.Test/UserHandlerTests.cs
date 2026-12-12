using Confluent.Kafka;
using FinNovaTech.Common;
using FinNovaTech.User.Application.Commands.Users;
using FinNovaTech.User.Application.Commands.Users.Handler;
using FinNovaTech.User.Application.Interfaces;
using FinNovaTech.User.Infrastructure.Services;
using Moq;
using UserEntity = FinNovaTech.User.Domain.Entities.User;

namespace FinNovaTech.User.Test
{
    public class UserHandlerTests
    {
        private readonly Mock<IUserRepository> _users = new();
        private readonly Mock<IUserLogRepository> _logs = new();
        private readonly Mock<IProducer<Null, string>> _producer = new();
        private readonly Argon2Hasher _hasher = new();

        private CreateUserHandler Handler() => new(_users.Object, new UserValidationService(), _logs.Object, _producer.Object, _hasher);

        [Theory]
        [InlineData("demo@example.test", true)]
        [InlineData("sin-arroba", false)]
        [InlineData("con espacio@example.test", false)]
        [InlineData("", false)]
        public async Task ValidateEmailFormat(string email, bool expected)
        {
            Assert.Equal(expected, await new UserValidationService().ValidateUserFormatEmailAsync(email));
        }

        [Fact]
        public async Task CreateUser_InvalidEmail_IsRejected()
        {
            var response = await Handler().Handle(new CreateUserCommand("demo", "sin-arroba", "clave-de-prueba", 1), CancellationToken.None);

            Assert.False(response.Success);
            _users.Verify(u => u.AddUserAsync(It.IsAny<UserEntity>()), Times.Never);
        }

        [Fact]
        public async Task CreateUser_DuplicatedEmail_IsRejected()
        {
            _users.Setup(u => u.EmailExistsAsync("demo@example.test")).ReturnsAsync(true);

            var response = await Handler().Handle(new CreateUserCommand("demo", "demo@example.test", "clave-de-prueba", 1), CancellationToken.None);

            Assert.False(response.Success);
            _users.Verify(u => u.AddUserAsync(It.IsAny<UserEntity>()), Times.Never);
        }

        [Fact]
        public async Task CreateUser_Valid_StoresVerifiableHashAndPublishesEvent()
        {
            UserEntity? stored = null;
            _users.Setup(u => u.AddUserAsync(It.IsAny<UserEntity>())).Callback<UserEntity>(u => stored = u);

            var response = await Handler().Handle(new CreateUserCommand("demo", "demo@example.test", "clave-de-prueba", 1), CancellationToken.None);

            Assert.True(response.Success);
            Assert.NotNull(stored);
            Assert.True(_hasher.VerifyPassword("clave-de-prueba", stored.Salt, stored.PasswordHash));
            _producer.Verify(p => p.ProduceAsync("user-created", It.IsAny<Message<Null, string>>(), It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
