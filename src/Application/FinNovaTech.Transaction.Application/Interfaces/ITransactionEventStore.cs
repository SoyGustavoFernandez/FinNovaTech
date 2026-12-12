using FinNovaTech.Transaction.Domain.Entities;

namespace FinNovaTech.Transaction.Application.Interfaces
{
    public interface ITransactionEventStore
    {
        Task SaveAsync(TransactionEvent transactionEvent);

        /// <summary>
        /// Guarda el evento solo si <paramref name="canAppend"/> lo permite según el historial de la cuenta.
        /// La lectura y la escritura son atómicas frente a otras operaciones sobre la misma cuenta.
        /// </summary>
        Task<bool> AppendIfAsync(TransactionEvent transactionEvent, Func<IEnumerable<TransactionEvent>, bool> canAppend, CancellationToken cancellationToken);

        Task<IEnumerable<TransactionEvent>> GetEventsByAccountIdAsync(int accountId);
    }
}