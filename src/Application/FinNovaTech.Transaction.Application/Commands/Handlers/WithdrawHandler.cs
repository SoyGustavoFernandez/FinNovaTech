using FinNovaTech.Common.Domain.Entities;
using FinNovaTech.Transaction.Application.Interfaces;
using FinNovaTech.Transaction.Domain.Entities;
using FinNovaTech.Transaction.Domain.Enums;
using MediatR;
using System.Net;

namespace FinNovaTech.Transaction.Application.Commands.Handlers
{
    public class WithdrawHandler : IRequestHandler<WithdrawCommand, Response<string>>
    {
        private readonly ITransactionEventStore _eventStore;

        public WithdrawHandler(ITransactionEventStore eventStore)
        {
            _eventStore = eventStore;
        }

        public async Task<Response<string>> Handle(WithdrawCommand request, CancellationToken cancellationToken)
        {
            if (request.Amount <= 0)
            {
                return new Response<string>(false, "El monto debe ser mayor a cero", null, (int)HttpStatusCode.BadRequest);
            }
            var transaction = new TransactionEvent
            {
                AccountId = request.AccountId,
                Amount = request.Amount,
                Type = TransactionType.Withdraw.ToString()
            };

            var saved = await _eventStore.AppendIfAsync(transaction, history => history.Balance() >= request.Amount, cancellationToken);
            if (!saved)
            {
                return new Response<string>(false, "Saldo insuficiente", null, (int)HttpStatusCode.BadRequest);
            }
            return new Response<string>(true, "Retiro realizado con éxito", null, (int)HttpStatusCode.OK);
        }
    }
}
