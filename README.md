# SCM-4269 - Equipment Rental System

## Student Information
- Student ID: 2124268
- Assignment Number: 4269
- Project: Equipment Rental / Rental Credits

## Architecture
The application contains two microservices:

1. RentalService
   - REST API
   - SOAP API
   - WebSocket notifications
   - JWT authentication and role-based authorization

2. CreditsService
   - gRPC API
   - Resource credit management

## Initial Resources
| Resource | Initial Credits |
|----------|-----------------|
| 4269-R1 | 4289 |
| 4269-R2 | 4294 |
| 4269-R3 | 4299 |

## Business Rule
Credits required = Quantity * Days

- Quantity must be positive.
- Rental days must be between 1 and 4.
- Insufficient credits must be rejected.

## Technologies
- .NET 10 / ASP.NET Core
- REST / OpenAPI
- gRPC / Protocol Buffers
- SOAP / CoreWCF
- WebSocket
- JWT
- Docker
- Kubernetes
- PowerShell CI/CD script

## Local Development

Start CreditsService:

dotnet run --project CreditsService --no-launch-profile --urls https://localhost:7001

Start RentalService:

Set the JWT_SECRET environment variable first.

dotnet run --project RentalService --no-launch-profile --urls http://localhost:5161

## API Endpoints
- GET /resources
- GET /rentals
- GET /rentals/{id}
- POST /rentals
- PUT /rentals/{id} (Admin)
- DELETE /rentals/{id} (Admin)
- GET /grpc-test
- SOAP /soap/availability
- WebSocket /ws

## Security
JWT tokens validate:
- Signature
- Issuer
- Audience
- Expiration

PUT and DELETE require the Admin role.

Secrets must be supplied at runtime and must not be committed.

## Kubernetes
Namespace: scm-4269

Deployment manifests are in the k8s directory.

The deployment requires Docker, kind and kubectl.

## CI/CD
Automation script: pipeline.ps1

The script restores, builds, tests, builds Docker images,
loads them into kind and deploys Kubernetes 

## Testing Status
Locally exercised:
- REST CRUD
- gRPC availability and credit changes
- SOAP availability response
- WebSocket notifications
- JWT 401 and role-based 403 responses

Still required:
- Automated integration tests
- gRPC failure and rollback tests
- SOAP Fault XML verification
- Docker and Kubernetes execution evidence
- CI/CD execution log

## Deployment Status
Docker and Kubernetes configurations have been created,
but container deployment has not yet been executed or verified.

## Submission
Private GitHub repository: SCM-4269
Submit the GitHub profile URL only.

## External Sources
- Assignment handout: SCM_Lecture0456_Lab 1
- Microsoft ASP.NET Core documentation
- CoreWCF documentation
- Docker documentation
- Kubernetes documentation
## Latest Automated Test Results

- Test framework: xUnit
- Target framework: .NET 10
- Total tests: 18
- Passed: 18
- Failed: 0
- Skipped: 0

Execution evidence:
`evidence/integration-tests.log`

## Verified Local API Results

- REST CRUD: Successful
- gRPC credit reservation and release: Successful
- gRPC failure: HTTP 503
- Insufficient credits: HTTP 409
- Invalid rental duration: HTTP 400
- Missing JWT: HTTP 401
- Non-admin DELETE: HTTP 403
- Admin DELETE: HTTP 204
- SOAP availability: HTTP 200
- SOAP invalid resource: HTTP 500 with SOAP Fault
- WebSocket subscription and notifications: Successful

## Known Limitations

- Docker and Kubernetes deployment not executed because of insufficient disk space on C:.
- CI/CD pipeline has not been executed end-to-end.
- NU1902 dependency vulnerability warning remains unresolved.
- Automated REST CRUD success-path tests are not yet implemented.