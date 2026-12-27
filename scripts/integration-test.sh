
#!/usr/bin/env bash

set -euo pipefail

BASE_URL="http://localhost:5000/api"
RUN_ID=$(date +%s)
PASSED=0

if [[ -z "${TOKEN:-}" ]]; then
    echo "ERROR: Export your admin TOKEN first."
    exit 1
fi

request() {
    local method="$1"
    local endpoint="$2"
    local expected="$3"
    local payload="${4:-}"

    local args=(
        -sS
        --max-time 15
        -X "$method"
        -H "Authorization: Bearer $TOKEN"
        -H "Content-Type: application/json"
        -w '\n%{http_code}'
    )

    if [[ -n "$payload" ]]; then
        args+=(-d "$payload")
    fi

    local response
    response=$(curl "${args[@]}" "$BASE_URL$endpoint")

    STATUS="${response##*$'\n'}"
    BODY="${response%$'\n'*}"

    if [[ ! "$STATUS" =~ ^($expected)$ ]]; then
        echo "[FAIL] $method $endpoint"
        echo "Expected: $expected | Actual: $STATUS"
        echo "$BODY"
        exit 1
    fi

    echo "[PASS] $method $endpoint ($STATUS)"
    PASSED=$((PASSED + 1))
}

get_id() {
    printf '%s' "$BODY" | python -c '
import json, sys, uuid

data = json.load(sys.stdin)

for key in ("id", "complaintId", "serviceRequestId", "requestId"):
    if data.get(key):
        print(uuid.UUID(str(data[key])))
        sys.exit(0)

sys.exit("ID extraction failed. Available properties: " + str(list(data.keys())))
'
}

echo "===== IDENTITY ====="

request GET "/auth/me" "200"
ADMIN_ID=$(get_id)

MANAGER_ID="e082de48-1a70-4769-88dc-d22b98b1f7e4"

request GET "/employees/$MANAGER_ID" "200"

echo "===== CUSTOMER ====="

request POST "/customers" "201" "{
    \"firstName\": \"Integration\",
    \"lastName\": \"Test\",
    \"email\": \"integration.$RUN_ID@example.test\",
    \"phoneNumber\": \"+1555${RUN_ID: -7}\",
    \"dateOfBirth\": \"1988-04-12\"
}"

CUSTOMER_ID=$(get_id)

echo "Customer ID: $CUSTOMER_ID"

request GET "/customers/$CUSTOMER_ID" "200"

request POST "/customers/$CUSTOMER_ID/addresses" "200|201" '{
    "addressType": "Residential",
    "addressLine1": "100 Main Street",
    "addressLine2": "Suite 4",
    "city": "Seattle",
    "state": "WA",
    "postalCode": "98101",
    "country": "US",
    "isPrimary": true
}'

request GET "/customers/$CUSTOMER_ID/addresses" "200"

request POST "/customers/$CUSTOMER_ID/relationships" "200|201" "{
    \"relationshipManagerId\": \"$MANAGER_ID\"
}"

request GET "/customers/$CUSTOMER_ID/relationships" "200"

echo "===== ACCOUNT ====="

request GET "/accounts/customer/$CUSTOMER_ID" "200"
request GET "/accounts/customer/$CUSTOMER_ID/summary" "200"

echo "===== COMPLAINT ====="

request GET "/complaints/categories" "200"

request POST "/complaints" "200|201" "{
    \"customerId\": \"$CUSTOMER_ID\",
    \"title\": \"Integration test complaint\",
    \"description\": \"Testing the complaint lifecycle.\",
    \"category\": \"Transaction\",
    \"priority\": \"Medium\"
}"

COMPLAINT_ID=$(get_id)

request PUT "/complaints/$COMPLAINT_ID/assignment" "200|204" "{
    \"assignedTo\": \"$ADMIN_ID\",
    \"comment\": \"Assigned for investigation.\"
}"

request PUT "/complaints/$COMPLAINT_ID/priority" "200|204" '{
    "priority": "High",
    "comment": "Integration test escalation."
}'

request PUT "/complaints/$COMPLAINT_ID/status" "200|204" '{
    "status": "InProgress",
    "comment": "Investigation started."
}'

request POST "/complaints/$COMPLAINT_ID/notes" "200|201|204" '{
    "comment": "Investigation completed."
}'

request POST "/complaints/$COMPLAINT_ID/resolution" "200|201|204" '{
    "resolutionDetails": "Test complaint successfully resolved."
}'

request PUT "/complaints/$COMPLAINT_ID/status" "200|204" '{
    "status": "Closed",
    "comment": "Resolution confirmed."
}'

request GET "/complaints/$COMPLAINT_ID" "200"
request GET "/complaints/customers/$CUSTOMER_ID" "200"

echo "===== SERVICE REQUEST ====="

request POST "/service-requests" "200|201" "{
    \"customerId\": \"$CUSTOMER_ID\",
    \"requestType\": \"ChequeBook\",
    \"description\": \"Integration test cheque book request\",
    \"priority\": \"Normal\"
}"

REQUEST_ID=$(get_id)

request GET "/service-requests/$REQUEST_ID" "200"

request PATCH "/service-requests/$REQUEST_ID/assign" "200|204" "\"$ADMIN_ID\""

request GET "/approvals/pending" "200"

request POST "/approvals/$REQUEST_ID/approve" "200|201|204" '{
    "remarks": "Verified and approved during integration testing."
}'

request GET "/approvals/$REQUEST_ID/history" "200"

echo "===== COMMUNICATION ====="

request POST "/communications" "200|201" "{
    \"serviceRequestId\": \"$REQUEST_ID\",
    \"customerId\": \"$CUSTOMER_ID\",
    \"channel\": \"Email\",
    \"subject\": \"Service request approved\",
    \"message\": \"Your cheque book request has been approved.\"
}"

request GET "/communications/customer/$CUSTOMER_ID" "200"

echo "===== CUSTOMER 360 DATA ====="

request GET "/customers/$CUSTOMER_ID/dashboard" "200"
request GET "/accounts/customer/$CUSTOMER_ID" "200"
request GET "/accounts/customer/$CUSTOMER_ID/summary" "200"
request GET "/complaints/customers/$CUSTOMER_ID" "200"
request GET "/service-requests/customer/$CUSTOMER_ID" "200"
request GET "/communications/customer/$CUSTOMER_ID" "200"

echo
echo "========================================"
echo "INTEGRATION SMOKE TESTS PASSED: $PASSED"
echo "Customer ID: $CUSTOMER_ID"
echo "Complaint ID: $COMPLAINT_ID"
echo "Service Request ID: $REQUEST_ID"
echo "========================================"
