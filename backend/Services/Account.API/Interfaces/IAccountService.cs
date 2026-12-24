using Account.API.DTOs;

namespace Account.API.Interfaces;

public interface IAccountService
{
    Task<AccountDto> CreateAccountAsync(CreateAccountDto dto);
    Task<AccountDto?> GetAccountByIdAsync(Guid accountId);
    Task<List<AccountDto>> GetAccountsByCustomerIdAsync(Guid customerId);
    Task<AccountSummaryDto> GetCustomerAccountSummaryAsync(Guid customerId);
}
