$ErrorActionPreference = "Stop"

Write-Host "Starting SCM-4269 Pipeline"

Write-Host "Step 1: Restore"
dotnet restore
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "Step 2: Build"
dotnet build --no-restore -c Release
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "Step 3: Tests"
dotnet test -c Release --no-build
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "Step 4: Docker Build"
docker build -f CreditsService/Dockerfile -t scm-4269-credits:1.0 .
if ($LASTEXITCODE -ne 0) { exit 1 }

docker build -f RentalService/Dockerfile -t scm-4269-rental:1.0 .
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "Step 5: Load Images into kind"
kind load docker-image scm-4269-credits:1.0
if ($LASTEXITCODE -ne 0) { exit 1 }

kind load docker-image scm-4269-rental:1.0
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "Step 6: Deploy Kubernetes"
kubectl apply -f k8s/
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "Step 7: Verify Rollout"
kubectl rollout status deployment/credits-service -n scm-4269
if ($LASTEXITCODE -ne 0) { exit 1 }

kubectl rollout status deployment/rental-service -n scm-4269
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "SCM-4269 Pipeline Completed"
