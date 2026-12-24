$root = Resolve-Path (Join-Path $PSScriptRoot "..")

Write-Host "Starting Banking Customer 360 development services..."
Write-Host "Stop this script's child processes with Ctrl+C or close the terminal."

Start-Process dotnet -ArgumentList "run --project `"$root\backend\Services\Identity.API\Identity.API.csproj`" --launch-profile http" -WorkingDirectory $root
Start-Process dotnet -ArgumentList "run --project `"$root\backend\Services\Customer.API\Customer.API.csproj`" --launch-profile http" -WorkingDirectory $root
Start-Process dotnet -ArgumentList "run --project `"$root\backend\Services\Account.API\Account.API.csproj`" --launch-profile http" -WorkingDirectory $root
Start-Process dotnet -ArgumentList "run --project `"$root\backend\Services\Complaint.API\Complaint.API.csproj`" --launch-profile http" -WorkingDirectory $root
Start-Process dotnet -ArgumentList "run --project `"$root\backend\Services\ServiceRequest.API\ServiceRequest.API.csproj`" --launch-profile http" -WorkingDirectory $root
Start-Process dotnet -ArgumentList "run --project `"$root\backend\Gateway\Banking.ApiGateway\Banking.ApiGateway.csproj`" --launch-profile http" -WorkingDirectory $root
Start-Process npm -ArgumentList "start" -WorkingDirectory (Join-Path $root "frontend\banking-portal")
