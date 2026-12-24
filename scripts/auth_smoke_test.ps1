[CmdletBinding()]
param(
    [string]$IdentityBaseUrl = "http://localhost:5005",
    [string]$AccountBaseUrl = "http://localhost:5002",
    [string]$CustomerBaseUrl = "http://localhost:5001",
    [string]$ComplaintBaseUrl = "http://localhost:5003",
    [string]$ServiceRequestBaseUrl = "http://localhost:5004",
    [switch]$ValidateOnly
)

$ErrorActionPreference = "Stop"

$baseUrls = @{
    Identity = $IdentityBaseUrl
    Account = $AccountBaseUrl
    Customer = $CustomerBaseUrl
    Complaint = $ComplaintBaseUrl
    ServiceRequest = $ServiceRequestBaseUrl
}

foreach ($entry in $baseUrls.GetEnumerator()) {
    $uri = $null
    if (-not [Uri]::TryCreate($entry.Value, [UriKind]::Absolute, [ref]$uri) -or
        $uri.Scheme -notin @("http", "https") -or
        $uri.Host -notin @("localhost", "127.0.0.1", "::1")) {
        throw "$($entry.Key)BaseUrl must be an absolute localhost HTTP(S) URL."
    }
}

if ($ValidateOnly) {
    Write-Output "Validated: all configured targets are localhost HTTP(S); the harness uses GET requests only and sends no requests in ValidateOnly mode."
    return
}

$tokenVariables = @{
    Admin = "BANKING360_TOKEN_ADMIN"
    RelationshipManager = "BANKING360_TOKEN_RELATIONSHIP_MANAGER"
    SupportAgent = "BANKING360_TOKEN_SUPPORT_AGENT"
    OperationsOfficer = "BANKING360_TOKEN_OPERATIONS_OFFICER"
}
$tokens = @{}
$missingTokenVariables = @()
foreach ($role in $tokenVariables.Keys) {
    $token = [Environment]::GetEnvironmentVariable($tokenVariables[$role])
    if ([string]::IsNullOrWhiteSpace($token)) {
        $missingTokenVariables += $tokenVariables[$role]
    }
    else {
        $tokens[$role] = $token
    }
}

if ($missingTokenVariables.Count -gt 0) {
    throw "Set role JWTs in these environment variables before running: $($missingTokenVariables -join ', '). Token values are not displayed by this script."
}

$protectedReadPaths = @{
    Identity = "/api/employees?page=1&pageSize=1"
    Account = "/api/transactions?page=1&pageSize=1"
    Customer = "/api/customers?page=1&pageSize=1"
    Complaint = "/api/complaints/dashboard"
    ServiceRequest = "/api/approvals/pending"
}
$tests = [System.Collections.Generic.List[object]]::new()

foreach ($service in $protectedReadPaths.Keys) {
    $tests.Add(@{
        Name = "$service rejects missing bearer token"
        Url = $baseUrls[$service].TrimEnd("/") + $protectedReadPaths[$service]
        Token = $null
        ExpectedStatus = 401
    })
    $tests.Add(@{
        Name = "$service rejects malformed bearer token"
        Url = $baseUrls[$service].TrimEnd("/") + $protectedReadPaths[$service]
        Token = "not-a-valid-jwt"
        ExpectedStatus = 401
    })
}

foreach ($role in $tokenVariables.Keys) {
    $identityStatus = if ($role -eq "Admin") { 200 } else { 403 }
    $tests.Add(@{
        Name = "Identity employee management for $role"
        Url = $IdentityBaseUrl.TrimEnd("/") + $protectedReadPaths.Identity
        Token = $tokens[$role]
        ExpectedStatus = $identityStatus
    })
    $tests.Add(@{
        Name = "Identity profile for $role"
        Url = $IdentityBaseUrl.TrimEnd("/") + "/api/auth/me"
        Token = $tokens[$role]
        ExpectedStatus = 200
    })

    $complaintStatus = if ($role -eq "SupportAgent") { 403 } else { 200 }
    $tests.Add(@{
        Name = "Complaint dashboard for $role"
        Url = $ComplaintBaseUrl.TrimEnd("/") + $protectedReadPaths.Complaint
        Token = $tokens[$role]
        ExpectedStatus = $complaintStatus
    })

    foreach ($service in @("Account", "Customer", "ServiceRequest")) {
        $tests.Add(@{
            Name = "$service authenticated read for $role"
            Url = $baseUrls[$service].TrimEnd("/") + $protectedReadPaths[$service]
            Token = $tokens[$role]
            ExpectedStatus = 200
        })
    }
}

foreach ($optionalToken in @(
    @{ Name = "expired"; Variable = "BANKING360_TOKEN_EXPIRED" },
    @{ Name = "revoked"; Variable = "BANKING360_TOKEN_REVOKED" }
)) {
    $token = [Environment]::GetEnvironmentVariable($optionalToken.Variable)
    if (-not [string]::IsNullOrWhiteSpace($token)) {
        foreach ($service in $protectedReadPaths.Keys) {
            $tests.Add(@{
                Name = "$service rejects $($optionalToken.Name) token"
                Url = $baseUrls[$service].TrimEnd("/") + $protectedReadPaths[$service]
                Token = $token
                ExpectedStatus = 401
            })
        }
    }
}

$handler = [System.Net.Http.HttpClientHandler]::new()
$handler.AllowAutoRedirect = $false
$client = [System.Net.Http.HttpClient]::new($handler)
$client.Timeout = [TimeSpan]::FromSeconds(10)
$failures = [System.Collections.Generic.List[string]]::new()

try {
    foreach ($test in $tests) {
        $request = [System.Net.Http.HttpRequestMessage]::new(
            [System.Net.Http.HttpMethod]::Get,
            $test.Url)
        if (-not [string]::IsNullOrWhiteSpace($test.Token)) {
            $request.Headers.Authorization =
                [System.Net.Http.Headers.AuthenticationHeaderValue]::new("Bearer", $test.Token)
        }

        try {
            $response = $client.SendAsync($request).GetAwaiter().GetResult()
            $actualStatus = [int]$response.StatusCode
            $response.Dispose()
            if ($actualStatus -ne $test.ExpectedStatus) {
                $failures.Add("$($test.Name): expected $($test.ExpectedStatus), received $actualStatus")
                Write-Output "FAIL $($test.Name): expected $($test.ExpectedStatus), received $actualStatus"
            }
            else {
                Write-Output "PASS $($test.Name): $actualStatus"
            }
        }
        catch [System.Net.Http.HttpRequestException] {
            $failures.Add("$($test.Name): HTTP request failed ($($_.Exception.GetType().Name))")
            Write-Output "FAIL $($test.Name): HTTP request failed"
        }
        catch [System.Threading.Tasks.TaskCanceledException] {
            $failures.Add("$($test.Name): request timed out")
            Write-Output "FAIL $($test.Name): request timed out"
        }
        finally {
            $request.Dispose()
        }
    }
}
finally {
    $client.Dispose()
    $handler.Dispose()
}

Write-Output "Completed $($tests.Count) read-only HTTP checks; failures: $($failures.Count)."
if ($failures.Count -gt 0) {
    exit 1
}
