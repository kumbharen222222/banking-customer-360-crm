using Account.API.DTOs;

namespace Account.API.Interfaces;

public interface ITransactionService
{
    Task<PagedResult<TransactionDto>> GetTransactionsByAccountIdAsync(
        Guid accountId, TransactionFilterQuery query);

    Task<PagedResult<TransactionDto>> GetFilteredTransactionsAsync(
        TransactionFilterQuery query);
}
