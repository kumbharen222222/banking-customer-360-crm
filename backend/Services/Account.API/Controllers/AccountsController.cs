using Account.API.DTOs;
using Account.API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Account.API.Controllers;

[ApiController]
[Authorize]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _accountService;
    private readonly ITransactionService _transactionService;

    public AccountsController(
        IAccountService accountService,
        ITransactionService transactionService)
    {
        _accountService = accountService;
        _transactionService = transactionService;
    }

    // POST /api/accounts
    [HttpPost]
    public async Task<ActionResult<AccountDto>> CreateAccount(
        [FromBody] CreateAccountDto dto,
        CancellationToken cancellationToken)
    {
        var created = await _accountService.CreateAccountAsync(
            dto,
            Request.Headers.Authorization.ToString(),
            cancellationToken);
        return CreatedAtAction(nameof(GetAccountById), new { id = created.AccountId }, created);
    }

    // GET /api/accounts/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AccountDto>> GetAccountById(Guid id)
    {
        var account = await _accountService.GetAccountByIdAsync(id);
        if (account is null)
            return NotFound(new { message = "Account not found." });

        return Ok(account);
    }

    // GET /api/accounts/customer/{id}
    [HttpGet("customer/{id:guid}")]
    public async Task<ActionResult<List<AccountDto>>> GetAccountsByCustomer(Guid id)
    {
        var accounts = await _accountService.GetAccountsByCustomerIdAsync(id);
        return Ok(accounts);
    }

    // GET /api/accounts/{id}/transactions
    [HttpGet("{id:guid}/transactions")]
    public async Task<ActionResult<PagedResult<TransactionDto>>> GetAccountTransactions(
        Guid id, [FromQuery] TransactionFilterQuery query)
    {
        var result = await _transactionService.GetTransactionsByAccountIdAsync(id, query);
        return Ok(result);
    }

    // GET /api/accounts/customer/{id}/summary
    [HttpGet("customer/{id:guid}/summary")]
    public async Task<ActionResult<AccountSummaryDto>> GetCustomerSummary(Guid id)
    {
        var summary = await _accountService.GetCustomerAccountSummaryAsync(id);
        return Ok(summary);
    }
}
