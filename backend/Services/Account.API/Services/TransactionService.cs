using Account.API.Data;
using Account.API.DTOs;
using Account.API.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Account.API.Services;

public class TransactionService : ITransactionService
{
    private readonly AccountDbContext _context;

    public TransactionService(AccountDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<TransactionDto>> GetTransactionsByAccountIdAsync(
        Guid accountId, TransactionFilterQuery query)
    {
        query.AccountId = accountId;
        return await GetFilteredTransactionsAsync(query);
    }

    public async Task<PagedResult<TransactionDto>> GetFilteredTransactionsAsync(
        TransactionFilterQuery query)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;

        var transactionsQuery = _context.Transactions
            .AsNoTracking()
            .Include(t => t.Account)
            .AsQueryable();

        if (query.AccountId.HasValue)
            transactionsQuery = transactionsQuery.Where(t => t.AccountId == query.AccountId.Value);

        if (query.CustomerId.HasValue)
            transactionsQuery = transactionsQuery.Where(t => t.Account.CustomerId == query.CustomerId.Value);

        if (query.FromDate.HasValue)
            transactionsQuery = transactionsQuery.Where(t => t.TransactionDate >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            transactionsQuery = transactionsQuery.Where(t => t.TransactionDate <= query.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(query.Type))
            transactionsQuery = transactionsQuery.Where(t => t.TransactionType == query.Type);

        if (!string.IsNullOrWhiteSpace(query.Category))
            transactionsQuery = transactionsQuery.Where(t => t.Category == query.Category);

        if (query.MinAmount.HasValue)
            transactionsQuery = transactionsQuery.Where(t => t.Amount >= query.MinAmount.Value);

        if (query.MaxAmount.HasValue)
            transactionsQuery = transactionsQuery.Where(t => t.Amount <= query.MaxAmount.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            transactionsQuery = transactionsQuery.Where(t =>
                t.Description.Contains(term) ||
                t.ReferenceNumber.Contains(term) ||
                t.Category.Contains(term));
        }

        var totalCount = await transactionsQuery.CountAsync();

        var items = await transactionsQuery
            .OrderByDescending(t => t.TransactionDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TransactionDto
            {
                TransactionId = t.TransactionId,
                AccountId = t.AccountId,
                MaskedAccountNumber = AccountService.MaskAccountNumber(t.Account.AccountNumber),
                ReferenceNumber = t.ReferenceNumber,
                TransactionType = t.TransactionType,
                Amount = t.Amount,
                BalanceAfter = t.BalanceAfter,
                Description = t.Description,
                Category = t.Category,
                TransactionDate = t.TransactionDate,
                Status = t.Status
            })
            .ToListAsync();

        return new PagedResult<TransactionDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
