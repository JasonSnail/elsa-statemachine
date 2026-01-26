#!/bin/bash
# =================================================
# C# Elsa Server Migration - 驗證腳本
# =================================================
# 用途：驗證 VB.NET + C# Elsa Server 分離架構是否正常運作
# =================================================

set -e

BASE_URL="http://localhost:5005"
GREEN='\033[0;32m'
RED='\033[0;31m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

echo "==========================================="
echo "  Elsa Server Migration 驗證測試"
echo "==========================================="
echo ""

# 1. 編譯測試
echo -e "${YELLOW}[1/5] 編譯測試...${NC}"
if dotnet build ../ElsaStateMachine.sln --nologo -v q; then
    echo -e "${GREEN}✓ 編譯成功${NC}"
else
    echo -e "${RED}✗ 編譯失敗${NC}"
    exit 1
fi
echo ""

# 2. 單元測試
echo -e "${YELLOW}[2/5] 單元測試...${NC}"
if dotnet test ../ElsaStateMachine.Tests --nologo -v q; then
    echo -e "${GREEN}✓ 測試通過${NC}"
else
    echo -e "${RED}✗ 測試失敗${NC}"
    exit 1
fi
echo ""

# 3. Health Check
echo -e "${YELLOW}[3/5] Health Check API...${NC}"
HEALTH_RESPONSE=$(curl -s "${BASE_URL}/health" 2>/dev/null || echo "FAILED")
if echo "$HEALTH_RESPONSE" | grep -q "healthy"; then
    echo -e "${GREEN}✓ Health Check 通過${NC}"
    echo "  Response: $HEALTH_RESPONSE"
else
    echo -e "${RED}✗ Health Check 失敗${NC}"
    echo "  請確認 Host 是否已啟動: dotnet run --project ../ElsaStateMachine.Host"
    exit 1
fi
echo ""

# 4. Elsa API 驗證
echo -e "${YELLOW}[4/5] Elsa Workflow API...${NC}"
WORKFLOW_RESPONSE=$(curl -s "${BASE_URL}/elsa/api/workflow-definitions" 2>/dev/null || echo "FAILED")
if echo "$WORKFLOW_RESPONSE" | grep -q "items\|totalCount"; then
    echo -e "${GREEN}✓ Elsa API 正常${NC}"
else
    echo -e "${YELLOW}⚠ Elsa API 回應異常 (可能需要認證)${NC}"
    echo "  Response: ${WORKFLOW_RESPONSE:0:100}..."
fi
echo ""

# 5. Swagger UI
echo -e "${YELLOW}[5/5] Swagger UI...${NC}"
SWAGGER_RESPONSE=$(curl -s -o /dev/null -w "%{http_code}" "${BASE_URL}/swagger/index.html" 2>/dev/null || echo "000")
if [ "$SWAGGER_RESPONSE" = "200" ]; then
    echo -e "${GREEN}✓ Swagger UI 可存取${NC}"
    echo "  URL: ${BASE_URL}/swagger"
else
    echo -e "${RED}✗ Swagger UI 無法存取 (HTTP $SWAGGER_RESPONSE)${NC}"
fi
echo ""

echo "==========================================="
echo -e "${GREEN}  驗證完成！${NC}"
echo "==========================================="
