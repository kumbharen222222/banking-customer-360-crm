using Complaint.API.Configuration;
using Complaint.API.Data;
using Complaint.API.DTOs;
using Complaint.API.Exceptions;
using Complaint.API.Interfaces;
using Complaint.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ComplaintEntity = Complaint.API.Models.Complaint;

namespace Complaint.API.Services;

public sealed class ComplaintService(
    ComplaintDbContext dbContext,
    IOptions<ComplaintSlaOptions> slaOptions) : IComplaintService
{
    private readonly ComplaintSlaOptions _sla = slaOptions.Value;

    public async Task<ComplaintListResponse> GetAllAsync(
        ComplaintListQuery query,
        string? assignedToUserId,
        CancellationToken cancellationToken)
    {
        return await GetListAsync(query, assignedToUserId, cancellationToken);
    }

    public async Task<ComplaintListResponse> GetForCustomerAsync(
        Guid customerId,
        ComplaintListQuery query,
        string? assignedToUserId,
        CancellationToken cancellationToken)
    {
        var customerExists = await dbContext.Customers.AnyAsync(
            customer => customer.CustomerId == customerId && customer.IsActive,
            cancellationToken);
        if (!customerExists)
        {
            throw new CustomerReferenceException();
        }

        return await GetListAsync(query with { CustomerId = customerId }, assignedToUserId, cancellationToken);
    }

    public async Task<ComplaintDetailResponse?> GetByIdAsync(
        Guid complaintId,
        string? assignedToUserId,
        CancellationToken cancellationToken)
    {
        var complaint = await GetComplaintWithDetails()
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.ComplaintId == complaintId, cancellationToken);

        if (complaint is null || !CanView(complaint, assignedToUserId))
        {
            return null;
        }

        return await ToDetailResponseAsync(complaint, cancellationToken);
    }

    public async Task<ComplaintDetailResponse> CreateAsync(
        CreateComplaintRequest request,
        string actorId,
        CancellationToken cancellationToken)
    {
        if (request.CustomerId == Guid.Empty)
        {
            throw new ComplaintValidationException("CustomerId must be a non-empty GUID.");
        }

        if (!Enum.IsDefined(request.Priority))
        {
            throw new ComplaintValidationException("Priority is not supported.");
        }

        var customer = await dbContext.Customers
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.CustomerId == request.CustomerId && item.IsActive,
                cancellationToken);
        if (customer is null)
        {
            throw new CustomerReferenceException();
        }

        var categoryName = request.Category.Trim();
        var category = await dbContext.ComplaintCategories
            .SingleOrDefaultAsync(
                item => item.CategoryName == categoryName && item.IsActive,
                cancellationToken);
        if (category is null)
        {
            throw new ComplaintValidationException("Category is not active or is not supported.");
        }

        var now = DateTimeOffset.UtcNow;
        var complaint = new ComplaintEntity
        {
            ComplaintId = Guid.NewGuid(),
            CustomerId = customer.CustomerId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CategoryId = category.CategoryId,
            Category = category,
            Priority = request.Priority,
            Status = ComplaintStatus.Open,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            SlaDueAtUtc = now.AddHours(_sla.GetHours(request.Priority))
        };

        dbContext.Complaints.Add(complaint);
        AddHistory(
            complaint,
            ComplaintEventType.Created,
            null,
            ComplaintStatus.Open.ToString(),
            null,
            actorId,
            now);

        await dbContext.SaveChangesAsync(cancellationToken);
        return await ToDetailResponseAsync(complaint, cancellationToken);
    }

    public async Task<ComplaintDetailResponse?> AssignAsync(
        Guid complaintId,
        AssignComplaintRequest request,
        string actorId,
        CancellationToken cancellationToken)
    {
        var complaint = await GetTrackedComplaintAsync(complaintId, cancellationToken);
        if (complaint is null)
        {
            return null;
        }

        if (complaint.Status is ComplaintStatus.Resolved or ComplaintStatus.Closed)
        {
            throw new ComplaintConflictException("Resolved or closed complaints cannot be assigned.");
        }

        var assignee = request.AssignedTo.Trim();
        if (string.Equals(complaint.AssignedTo, assignee, StringComparison.OrdinalIgnoreCase))
        {
            throw new ComplaintConflictException("The complaint is already assigned to that employee.");
        }

        var now = DateTimeOffset.UtcNow;
        var oldAssignee = complaint.AssignedTo;
        var oldStatus = complaint.Status;
        complaint.AssignedTo = assignee;
        if (complaint.Status == ComplaintStatus.Open)
        {
            complaint.Status = ComplaintStatus.Assigned;
        }
        complaint.UpdatedAtUtc = now;

        AddHistory(
            complaint,
            ComplaintEventType.Assigned,
            oldAssignee,
            assignee,
            NormalizeComment(request.Comment),
            actorId,
            now);
        if (oldStatus != complaint.Status)
        {
            AddHistory(
                complaint,
                ComplaintEventType.StatusChanged,
                oldStatus.ToString(),
                complaint.Status.ToString(),
                null,
                actorId,
                now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await ToDetailResponseAsync(complaint, cancellationToken);
    }

    public async Task<ComplaintDetailResponse?> ChangePriorityAsync(
        Guid complaintId,
        ChangeComplaintPriorityRequest request,
        string actorId,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Priority))
        {
            throw new ComplaintValidationException("Priority is not supported.");
        }

        var complaint = await GetTrackedComplaintAsync(complaintId, cancellationToken);
        if (complaint is null)
        {
            return null;
        }

        if (complaint.Status is ComplaintStatus.Resolved or ComplaintStatus.Closed)
        {
            throw new ComplaintConflictException("Priority cannot be changed after a complaint is resolved.");
        }

        if (complaint.Priority == request.Priority)
        {
            throw new ComplaintConflictException("The complaint already has that priority.");
        }

        var now = DateTimeOffset.UtcNow;
        var oldPriority = complaint.Priority;
        complaint.Priority = request.Priority;
        complaint.SlaDueAtUtc = complaint.CreatedAtUtc.AddHours(_sla.GetHours(request.Priority));
        complaint.UpdatedAtUtc = now;

        AddHistory(
            complaint,
            ComplaintEventType.PriorityChanged,
            oldPriority.ToString(),
            request.Priority.ToString(),
            NormalizeComment(request.Comment),
            actorId,
            now);

        await dbContext.SaveChangesAsync(cancellationToken);
        return await ToDetailResponseAsync(complaint, cancellationToken);
    }

    public async Task<ComplaintDetailResponse?> ChangeStatusAsync(
        Guid complaintId,
        ChangeComplaintStatusRequest request,
        string actorId,
        bool canClose,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Status))
        {
            throw new ComplaintValidationException("Status is not supported.");
        }

        var complaint = await GetTrackedComplaintAsync(complaintId, cancellationToken);
        if (complaint is null)
        {
            return null;
        }

        if (request.Status == ComplaintStatus.InProgress && complaint.Status == ComplaintStatus.Assigned)
        {
            await SetStatusAsync(
                complaint,
                request.Status,
                ComplaintEventType.StatusChanged,
                request.Comment,
                actorId,
                cancellationToken);
            return await ToDetailResponseAsync(complaint, cancellationToken);
        }

        if (request.Status == ComplaintStatus.Closed && complaint.Status == ComplaintStatus.Resolved)
        {
            if (!canClose)
            {
                throw new ComplaintValidationException("Only a complaint supervisor or administrator can close a complaint.");
            }

            var now = DateTimeOffset.UtcNow;
            complaint.ClosedAtUtc = now;
            await SetStatusAsync(
                complaint,
                request.Status,
                ComplaintEventType.Closed,
                request.Comment,
                actorId,
                cancellationToken,
                now);
            return await ToDetailResponseAsync(complaint, cancellationToken);
        }

        throw new ComplaintConflictException("Only Assigned complaints can move to InProgress and only Resolved complaints can move to Closed.");
    }

    public async Task<ComplaintDetailResponse?> AddNoteAsync(
        Guid complaintId,
        AddComplaintNoteRequest request,
        string actorId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var complaint = await GetTrackedComplaintAsync(complaintId, cancellationToken);
        if (complaint is null || !CanView(complaint, canManageAll ? null : actorId))
        {
            return null;
        }

        if (complaint.Status == ComplaintStatus.Closed)
        {
            throw new ComplaintConflictException("Notes cannot be added to a closed complaint.");
        }

        var now = DateTimeOffset.UtcNow;
        complaint.UpdatedAtUtc = now;
        AddHistory(
            complaint,
            ComplaintEventType.NoteAdded,
            null,
            null,
            request.Comment.Trim(),
            actorId,
            now);

        await dbContext.SaveChangesAsync(cancellationToken);
        return await ToDetailResponseAsync(complaint, cancellationToken);
    }

    public async Task<ComplaintDetailResponse?> ResolveAsync(
        Guid complaintId,
        ResolveComplaintRequest request,
        string actorId,
        bool canManageAll,
        CancellationToken cancellationToken)
    {
        var complaint = await GetTrackedComplaintAsync(complaintId, cancellationToken);
        if (complaint is null || !CanView(complaint, canManageAll ? null : actorId))
        {
            return null;
        }

        if (complaint.Status != ComplaintStatus.InProgress)
        {
            throw new ComplaintConflictException("Only an InProgress complaint can be resolved.");
        }

        var now = DateTimeOffset.UtcNow;
        complaint.ResolutionDetails = request.ResolutionDetails.Trim();
        complaint.ResolvedAtUtc = now;
        await SetStatusAsync(
            complaint,
            ComplaintStatus.Resolved,
            ComplaintEventType.Resolved,
            request.ResolutionDetails,
            actorId,
            cancellationToken,
            now);

        return await ToDetailResponseAsync(complaint, cancellationToken);
    }

    public async Task<ComplaintDashboardResponse> GetDashboardAsync(
        string? assignedToUserId,
        CancellationToken cancellationToken)
    {
        var query = ScopeQuery(dbContext.Complaints.AsNoTracking(), assignedToUserId);
        var statusCounts = await query
            .GroupBy(complaint => complaint.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var dueSoonLimit = now.AddHours(_sla.ApproachingDeadlineHours);
        var overdueQuery = query.Where(complaint =>
            complaint.Status != ComplaintStatus.Resolved &&
            complaint.Status != ComplaintStatus.Closed &&
            complaint.SlaDueAtUtc < now);
        var dueSoonQuery = query.Where(complaint =>
            complaint.Status != ComplaintStatus.Resolved &&
            complaint.Status != ComplaintStatus.Closed &&
            complaint.SlaDueAtUtc >= now &&
            complaint.SlaDueAtUtc <= dueSoonLimit);
        var overdue = await overdueQuery.CountAsync(cancellationToken);
        var dueSoon = await dueSoonQuery.CountAsync(cancellationToken);

        int Count(ComplaintStatus status) =>
            statusCounts.SingleOrDefault(item => item.Status == status)?.Count ?? 0;

        return new ComplaintDashboardResponse(
            statusCounts.Sum(item => item.Count),
            Count(ComplaintStatus.Open),
            Count(ComplaintStatus.Assigned),
            Count(ComplaintStatus.InProgress),
            Count(ComplaintStatus.Resolved),
            Count(ComplaintStatus.Closed),
            overdue,
            dueSoon);
    }

    public async Task<IReadOnlyList<ComplaintCategoryResponse>> GetCategoriesAsync(
        CancellationToken cancellationToken)
    {
        return await dbContext.ComplaintCategories
            .AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.CategoryName)
            .Select(category => new ComplaintCategoryResponse(category.CategoryId, category.CategoryName))
            .ToListAsync(cancellationToken);
    }

    private async Task<ComplaintListResponse> GetListAsync(
        ComplaintListQuery filter,
        string? assignedToUserId,
        CancellationToken cancellationToken)
    {
        if (filter.CreatedFromUtc.HasValue &&
            filter.CreatedToUtc.HasValue &&
            filter.CreatedFromUtc.Value.ToUniversalTime() > filter.CreatedToUtc.Value.ToUniversalTime())
        {
            throw new ComplaintValidationException("CreatedFromUtc must be earlier than or equal to CreatedToUtc.");
        }

        var query = ApplyFilters(dbContext.Complaints.AsNoTracking(), filter, assignedToUserId);
        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);
        var offset = (long)(filter.Page - 1) * filter.PageSize;

        List<ComplaintEntity> complaints;
        if (offset > int.MaxValue)
        {
            complaints = [];
        }
        else
        {
            complaints = await query
                .Include(complaint => complaint.Category)
                .OrderByDescending(complaint => complaint.CreatedAtUtc)
                .ThenBy(complaint => complaint.ComplaintId)
                .Skip((int)offset)
                .Take(filter.PageSize)
                .ToListAsync(cancellationToken);
        }

        var now = DateTimeOffset.UtcNow;
        return new ComplaintListResponse(
            complaints.Select(complaint => ToSummaryResponse(complaint, now)).ToArray(),
            filter.Page,
            filter.PageSize,
            totalCount,
            totalPages);
    }

    private IQueryable<ComplaintEntity> ApplyFilters(
        IQueryable<ComplaintEntity> query,
        ComplaintListQuery filter,
        string? assignedToUserId)
    {
        query = ScopeQuery(query, assignedToUserId);

        if (filter.CustomerId.HasValue)
        {
            query = query.Where(complaint => complaint.CustomerId == filter.CustomerId.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(complaint => complaint.Status == filter.Status.Value);
        }

        if (filter.Priority.HasValue)
        {
            query = query.Where(complaint => complaint.Priority == filter.Priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            var category = filter.Category.Trim();
            query = query.Where(complaint => complaint.Category.CategoryName == category);
        }

        if (!string.IsNullOrWhiteSpace(filter.AssignedTo))
        {
            var assignedTo = filter.AssignedTo.Trim();
            query = query.Where(complaint => complaint.AssignedTo == assignedTo);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            query = query.Where(complaint =>
                complaint.Title.Contains(search) ||
                complaint.Description.Contains(search));
        }

        if (filter.CreatedFromUtc.HasValue)
        {
            var createdFromUtc = filter.CreatedFromUtc.Value.ToUniversalTime();
            query = query.Where(complaint => complaint.CreatedAtUtc >= createdFromUtc);
        }

        if (filter.CreatedToUtc.HasValue)
        {
            var createdToUtc = filter.CreatedToUtc.Value.ToUniversalTime();
            query = query.Where(complaint => complaint.CreatedAtUtc <= createdToUtc);
        }

        if (filter.Overdue.HasValue)
        {
            var now = DateTimeOffset.UtcNow;
            var overdue = query.Where(complaint =>
                complaint.Status != ComplaintStatus.Resolved &&
                complaint.Status != ComplaintStatus.Closed &&
                complaint.SlaDueAtUtc < now);
            query = filter.Overdue.Value
                ? overdue
                : query.Where(complaint =>
                    complaint.Status == ComplaintStatus.Resolved ||
                    complaint.Status == ComplaintStatus.Closed ||
                    complaint.SlaDueAtUtc >= now);
        }

        return query;
    }

    private static IQueryable<ComplaintEntity> ScopeQuery(
        IQueryable<ComplaintEntity> query,
        string? assignedToUserId) =>
        assignedToUserId is null
            ? query
            : query.Where(complaint => complaint.AssignedTo == assignedToUserId);

    private async Task<ComplaintEntity?> GetTrackedComplaintAsync(
        Guid complaintId,
        CancellationToken cancellationToken) =>
        await GetComplaintWithDetails()
            .SingleOrDefaultAsync(complaint => complaint.ComplaintId == complaintId, cancellationToken);

    private IQueryable<ComplaintEntity> GetComplaintWithDetails() =>
        dbContext.Complaints
            .Include(complaint => complaint.Category)
            .Include(complaint => complaint.History);

    private async Task<ComplaintDetailResponse> ToDetailResponseAsync(
        ComplaintEntity complaint,
        CancellationToken cancellationToken)
    {
        var customerDisplayName = await dbContext.Customers
            .AsNoTracking()
            .Where(customer => customer.CustomerId == complaint.CustomerId)
            .Select(customer => customer.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        return new ComplaintDetailResponse(
            complaint.ComplaintId,
            complaint.CustomerId,
            customerDisplayName,
            complaint.Title,
            complaint.Description,
            complaint.CategoryId,
            complaint.Category.CategoryName,
            complaint.Priority,
            complaint.Status,
            complaint.AssignedTo,
            complaint.CreatedAtUtc,
            complaint.UpdatedAtUtc,
            complaint.SlaDueAtUtc,
            complaint.ResolvedAtUtc,
            complaint.ClosedAtUtc,
            complaint.ResolutionDetails,
            IsOverdue(complaint, now),
            complaint.History
                .OrderBy(history => history.ChangedAtUtc)
                .Select(ToHistoryResponse)
                .ToArray());
    }

    private ComplaintSummaryResponse ToSummaryResponse(ComplaintEntity complaint, DateTimeOffset now)
    {
        var overdue = IsOverdue(complaint, now);
        var dueSoon = !overdue &&
                      complaint.Status is not ComplaintStatus.Resolved and not ComplaintStatus.Closed &&
                      complaint.SlaDueAtUtc <= now.AddHours(_sla.ApproachingDeadlineHours);

        return new ComplaintSummaryResponse(
            complaint.ComplaintId,
            complaint.CustomerId,
            complaint.Title,
            complaint.Category.CategoryName,
            complaint.Priority,
            complaint.Status,
            complaint.AssignedTo,
            complaint.CreatedAtUtc,
            complaint.SlaDueAtUtc,
            complaint.ResolvedAtUtc,
            overdue,
            dueSoon);
    }

    private static ComplaintHistoryResponse ToHistoryResponse(ComplaintHistory history) =>
        new(
            history.HistoryId,
            history.EventType,
            history.OldValue,
            history.NewValue,
            history.Comment,
            history.ChangedBy,
            history.ChangedAtUtc);

    private async Task SetStatusAsync(
        ComplaintEntity complaint,
        ComplaintStatus status,
        ComplaintEventType eventType,
        string? comment,
        string actorId,
        CancellationToken cancellationToken,
        DateTimeOffset? changedAtUtc = null)
    {
        var now = changedAtUtc ?? DateTimeOffset.UtcNow;
        var oldStatus = complaint.Status;
        complaint.Status = status;
        complaint.UpdatedAtUtc = now;
        AddHistory(
            complaint,
            eventType,
            oldStatus.ToString(),
            status.ToString(),
            NormalizeComment(comment),
            actorId,
            now);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void AddHistory(
        ComplaintEntity complaint,
        ComplaintEventType eventType,
        string? oldValue,
        string? newValue,
        string? comment,
        string actorId,
        DateTimeOffset changedAtUtc)
    {
        var history = new ComplaintHistory
        {
            HistoryId = Guid.NewGuid(),
            ComplaintId = complaint.ComplaintId,
            EventType = eventType,
            OldValue = oldValue,
            NewValue = newValue,
            Comment = comment,
            ChangedBy = actorId,
            ChangedAtUtc = changedAtUtc
        };
        complaint.History.Add(history);
        dbContext.ComplaintHistories.Add(history);
    }

    private static bool CanView(ComplaintEntity complaint, string? assignedToUserId) =>
        assignedToUserId is null ||
        string.Equals(complaint.AssignedTo, assignedToUserId, StringComparison.Ordinal);

    private static bool IsOverdue(ComplaintEntity complaint, DateTimeOffset now) =>
        complaint.Status is not ComplaintStatus.Resolved and not ComplaintStatus.Closed &&
        complaint.SlaDueAtUtc < now;

    private static string? NormalizeComment(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
}
