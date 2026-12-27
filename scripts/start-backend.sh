
#!/usr/bin/env bash

set -e

cd "$(dirname "$0")/.."

export ASPNETCORE_ENVIRONMENT=Development
export DOTNET_ENVIRONMENT=Development

PIDS=()

cleanup() {
    echo "Stopping backend applications..."

    for pid in "${PIDS[@]}"; do
        kill "$pid" 2>/dev/null || true
    done

    wait 2>/dev/null || true
}

trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

start_service() {
    local name="$1"
    local project="$2"
    local port="$3"

    echo "Starting $name on port $port..."

    dotnet run \
        --project "$project" \
        --no-build \
        --no-launch-profile \
        --urls "http://localhost:$port" &

    PIDS+=("$!")
}

echo "Building backend solution..."

dotnet build backend/BankingCustomer360.slnx

start_service "Identity.API" \
    "backend/Services/Identity.API" 5005

start_service "Customer.API" \
    "backend/Services/Customer.API" 5001

start_service "Account.API" \
    "backend/Services/Account.API" 5002

start_service "Complaint.API" \
    "backend/Services/Complaint.API" 5003

start_service "ServiceRequest.API" \
    "backend/Services/ServiceRequest.API" 5004

start_service "API Gateway" \
    "backend/Gateway/Banking.ApiGateway" 5000

echo "Backend applications launched."
echo "Press Ctrl+C to stop."

wait -n
