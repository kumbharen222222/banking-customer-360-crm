#!/usr/bin/env bash
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PIDS=()

cleanup() {
  for PID in "${PIDS[@]}"; do kill "$PID" 2>/dev/null || true; done
}
trap cleanup EXIT INT TERM

dotnet run --project "$ROOT/backend/Services/Identity.API/Identity.API.csproj" --launch-profile http &
PIDS+=($!)
dotnet run --project "$ROOT/backend/Services/Customer.API/Customer.API.csproj" --launch-profile http &
PIDS+=($!)
dotnet run --project "$ROOT/backend/Services/Account.API/Account.API.csproj" --launch-profile http &
PIDS+=($!)
dotnet run --project "$ROOT/backend/Services/Complaint.API/Complaint.API.csproj" --launch-profile http &
PIDS+=($!)
dotnet run --project "$ROOT/backend/Services/ServiceRequest.API/ServiceRequest.API.csproj" --launch-profile http &
PIDS+=($!)
dotnet run --project "$ROOT/backend/Gateway/Banking.ApiGateway/Banking.ApiGateway.csproj" --launch-profile http &
PIDS+=($!)
(cd "$ROOT/frontend/banking-portal" && npm start) &
PIDS+=($!)

wait
