using FinNovaTech.Transaction.Application.Commands;
using FinNovaTech.Transaction.Application.Commands.Handlers;
using FinNovaTech.Transaction.Application.Interfaces;
using FinNovaTech.Transaction.Application.Queries;
using FinNovaTech.Transaction.Application.Queries.Handlers;
using FinNovaTech.Transaction.Domain.Entities;
using Moq;
using System.Net;

namespace FinNovaTech.Transaction.Test
{
    public class TransactionHandlerTests
    {
        private readonly Mock<ITransactionEventStore> _store = new();
        private readonly List<TransactionEvent> _saved = [];

        private void GivenHistory(params (string Type, decimal Amount)[] history)
        {
            var events = history.Select(h => new TransactionEvent { AccountId = 1, Type = h.Type, Amount = h.Amount }).ToList();
            _store.Setup(s => s.GetEventsByAccountIdAsync(1)).ReturnsAsync(events);
            _store.Setup(s => s.AppendIfAsync(It.IsAny<TransactionEvent>(), It.IsAny<Func<IEnumerable<TransactionEvent>, bool>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((TransactionEvent e, Func<IEnumerable<TransactionEvent>, bool> canAppend, CancellationToken _) =>
                {
                    if (!canAppend(events)) return false;
                    _saved.Add(e);
                    return true;
                });
        }

        [Theory]
        [InlineData(30)]
        [InlineData(70)]
        public async Task Withdraw_WithinBalance_SavesEvent(int amount)
        {
            GivenHistory(("Deposit", 100), ("Withdraw", 30));

            var response = await new WithdrawHandler(_store.Object).Handle(new WithdrawCommand(1, amount), CancellationToken.None);

            Assert.True(response.Success);
            var saved = Assert.Single(_saved);
            Assert.Equal("Withdraw", saved.Type);
            Assert.Equal(amount, saved.Amount);
        }

        [Theory]
        [InlineData(70.01)]
        [InlineData(1000)]
        public async Task Withdraw_OverBalance_IsRejected(double amount)
        {
            GivenHistory(("Deposit", 100), ("Withdraw", 30));

            var response = await new WithdrawHandler(_store.Object).Handle(new WithdrawCommand(1, (decimal)amount), CancellationToken.None);

            Assert.False(response.Success);
            Assert.Equal((int)HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Empty(_saved);
        }

        [Fact]
        public async Task Withdraw_AccountWithoutMovements_IsRejected()
        {
            GivenHistory();

            var response = await new WithdrawHandler(_store.Object).Handle(new WithdrawCommand(1, 1), CancellationToken.None);

            Assert.False(response.Success);
            Assert.Empty(_saved);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task DepositAndWithdraw_NonPositiveAmount_AreRejected(int amount)
        {
            var withdraw = await new WithdrawHandler(_store.Object).Handle(new WithdrawCommand(1, amount), CancellationToken.None);
            var deposit = await new DepositHandler(_store.Object).Handle(new DepositCommand(1, amount), CancellationToken.None);

            Assert.False(withdraw.Success);
            Assert.False(deposit.Success);
            _store.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Deposit_SavesEvent()
        {
            var response = await new DepositHandler(_store.Object).Handle(new DepositCommand(1, 50), CancellationToken.None);

            Assert.True(response.Success);
            _store.Verify(s => s.SaveAsync(It.Is<TransactionEvent>(e => e.AccountId == 1 && e.Amount == 50 && e.Type == "Deposit")), Times.Once);
        }

        [Fact]
        public async Task GetBalance_AddsDepositsAndSubtractsWithdrawals()
        {
            GivenHistory(("Deposit", 100), ("Withdraw", 30), ("Deposit", 5));

            var response = await new GetBalanceHandler(_store.Object).Handle(new GetBalanceQuery(1), CancellationToken.None);

            Assert.Equal(75, response.Data);
        }

        [Fact]
        public async Task GetBalance_AccountWithoutMovements_ReturnsNotFound()
        {
            GivenHistory();

            var response = await new GetBalanceHandler(_store.Object).Handle(new GetBalanceQuery(1), CancellationToken.None);

            Assert.Equal((int)HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
