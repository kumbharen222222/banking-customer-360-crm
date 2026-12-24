-- Optional local-only fixture for Complaint.API testing; never apply to production.
INSERT INTO Customers (CustomerId, DisplayName, IsActive, UpdatedAtUtc)
VALUES (
    '3AF73D23-F49C-4C8A-8EC4-4C2390D5C6E8',
    'Complaint API Test Customer',
    1,
    strftime('%Y-%m-%d %H:%M:%f', 'now')
)
ON CONFLICT (CustomerId) DO UPDATE SET
    DisplayName = excluded.DisplayName,
    IsActive = excluded.IsActive,
    UpdatedAtUtc = excluded.UpdatedAtUtc;
