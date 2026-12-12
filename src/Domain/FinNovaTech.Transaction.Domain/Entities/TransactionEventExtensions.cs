using FinNovaTech.Transaction.Domain.Enums;

namespace FinNovaTech.Transaction.Domain.Entities
{
    public static class TransactionEventExtensions
    {
        /// <summary>
        /// Saldo resultante de aplicar los eventos: los depósitos suman y los retiros restan.
        /// </summary>
        public static decimal Balance(this IEnumerable<TransactionEvent> events) =>
            events.Sum(e => Enum.Parse<TransactionType>(e.Type) == TransactionType.Deposit ? e.Amount : -e.Amount);
    }
}
