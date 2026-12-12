using Confluent.Kafka;
using FinNovaTech.Account.Application.Commands;
using FinNovaTech.Account.Application.Commands.Handlers;
using FinNovaTech.Account.Application.Interfaces;
using FinNovaTech.Account.Domain.Enums;
using FinNovaTech.Common.Domain.Entities;
using Moq;
using System.Net;
using AccountEntity = FinNovaTech.Account.Domain.Entities.Account;

namespace FinNovaTech.Account.Test
{
    public class AccountHandlerTests
    {
        private readonly Mock<IAccountRepository> _accounts = new();
        private readonly Mock<IProducer<Null, string>> _producer = new();
        private readonly Mock<IConsumer<Ignore, string>> _consumer = new();

        private void GivenUserValidation(string answer) =>
            _consumer.Setup(c => c.Consume(It.IsAny<CancellationToken>()))
                .Returns(new ConsumeResult<Ignore, string> { Message = new Message<Ignore, string> { Value = answer } });

        private Task<Response<int>> CreateAccount() =>
            new CreateAccountHandler(_accounts.Object, _producer.Object, _consumer.Object)
                .Handle(new CreateAccountCommand(7, default(AccountType)), CancellationToken.None);

        [Fact]
        public async Task CreateAccount_ExistingUser_SavesAccount()
        {
            GivenUserValidation("true");

            var response = await CreateAccount();

            Assert.True(response.Success);
            _accounts.Verify(a => a.CreateAsync(It.Is<AccountEntity>(e => e.UserId == 7)), Times.Once);
        }

        [Fact]
        public async Task CreateAccount_UnknownUser_IsRejected()
        {
            GivenUserValidation("false");

            var response = await CreateAccount();

            Assert.False(response.Success);
            _accounts.Verify(a => a.CreateAsync(It.IsAny<AccountEntity>()), Times.Never);
        }

        [Fact]
        public async Task UpdateAccount_UnknownAccount_ReturnsNotFound()
        {
            var response = await new UpdateAccountHandler(_accounts.Object)
                .Handle(new UpdateAccountCommand(99, 7, default(AccountType)), CancellationToken.None);

            Assert.Equal((int)HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
