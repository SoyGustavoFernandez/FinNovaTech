using FinNovaTech.Transaction.Application.Interfaces;
using FinNovaTech.Transaction.Domain.Entities;
using FinNovaTech.Transaction.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FinNovaTech.Transaction.Infrastructure.Repositories
{
    public class TransactionEventStore : ITransactionEventStore
    {
        private readonly ApplicationDbContext _context;

        public TransactionEventStore(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task SaveAsync(TransactionEvent transactionEvent)
        {
            _context.TransactionEvents.Add(transactionEvent);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> AppendIfAsync(TransactionEvent transactionEvent, Func<IEnumerable<TransactionEvent>, bool> canAppend, CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            // UPDLOCK + HOLDLOCK: otro retiro sobre la misma cuenta espera a que termine esta transacción.
            var history = await _context.TransactionEvents
                .FromSqlInterpolated($"SELECT * FROM TransactionEvents WITH (UPDLOCK, HOLDLOCK) WHERE AccountId = {transactionEvent.AccountId}")
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            if (!canAppend(history))
            {
                return false;
            }

            _context.TransactionEvents.Add(transactionEvent);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        public async Task<IEnumerable<TransactionEvent>> GetEventsByAccountIdAsync(int accountId)
        {
            return await _context.TransactionEvents.Where(e => e.AccountId == accountId).OrderBy(e => e.Timestamp).ToListAsync();
        }
    }
}