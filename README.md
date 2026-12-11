# Inventory Management System – Backend API

A production-deployed inventory management backend built with ASP.NET Core Web API, C#, Entity Framework Core and Microsoft SQL Server.

The API provides the business logic and data services for an inventory management application, supporting product management, stock control, supplier management, reporting and user administration.

## Live Application

- **Frontend:** https://purple-hill-086292810.6.azurestaticapps.net
- **Backend API:** https://vutomi-inventory-api-2026-a0fpd7gkdqgnbcfw.southafricanorth-01.azurewebsites.net
- **Frontend Repository:** https://github.com/Vutomimk/inventory-management-frontend

## Features

- JWT-based user authentication.
- Role-based access control.
- Product management.
- Category management.
- Supplier management.
- Stock movement tracking.
- Dashboard analytics.
- Bulk inventory import from Excel.
- User account management.
- RESTful API endpoints.
- Entity Framework Core database access.
- Automated integration and unit tests.

## Technology Stack

| Technology | Purpose |
|---|---|
| C# | Backend programming language |
| .NET 10 | Application framework |
| ASP.NET Core Web API | REST API development |
| Entity Framework Core 10 | Object-relational mapping |
| Microsoft SQL Server | Relational database |
| ASP.NET Core Identity | User and role management |
| JWT | Authentication |
| Swagger / OpenAPI | API documentation |
| xUnit | Automated testing |
| SQLite | Test database provider |
| Azure App Service | Production hosting |

## Architecture

The backend is organised into separate projects to keep responsibilities clearly separated.

```text
InventoryManagement/
│
├── InventoryManagement.API/
│   ├── Controllers/
│   ├── Services/
│   ├── Program.cs
│   └── API configuration
│
├── InventoryManagement.Application/
│   └── Application logic and contracts
│
├── InventoryManagement.Domain/
│   └── Domain models and core rules
│
├── InventoryManagement.Infrastructure/
│   └── Database and infrastructure services
│
├── InventoryManagement.Tests/
│   └── Unit and integration tests
│
└── InventoryManagement.slnx
```

### API Controllers

| Controller | Responsibility |
|---|---|
| AuthController | Authentication |
| ProductsController | Product operations |
| CategoriesController | Category operations |
| SuppliersController | Supplier operations |
| StockMovementsController | Stock activity |
| DashboardController | Dashboard data |
| BulkImportController | Excel bulk import |
| UsersController | User administration |

## Getting Started

### Prerequisites

Install the following:

- .NET 10 SDK
- Microsoft SQL Server
- SQL Server Management Studio (recommended)
- Git

### 1. Clone the repository

```bash
git clone https://github.com/Vutomimk/inventory-management-api.git
cd inventory-management-api
```

### 2. Restore dependencies

```bash
dotnet restore InventoryManagement.slnx
```

### 3. Configure application settings

The API requires the following configuration values:

| Configuration key | Purpose |
|---|---|
| ConnectionStrings:DefaultConnection | SQL Server connection |
| Jwt:Key | JWT signing key |
| Jwt:Issuer | Token issuer |
| Jwt:Audience | Token audience |

For local development, these can be configured through environment variables.

Example PowerShell configuration:

```powershell
$env:ConnectionStrings__DefaultConnection = "YOUR_LOCAL_SQL_SERVER_CONNECTION_STRING"
$env:Jwt__Key = "YOUR_SECRET_KEY_AT_LEAST_32_BYTES_LONG"
$env:Jwt__Issuer = "InventoryManagement"
$env:Jwt__Audience = "InventoryManagementUsers"
```

Replace the example values with your own local development settings.

**Security:** Never commit database passwords, JWT signing keys, production credentials or other secrets to GitHub.

### 4. Apply database migrations

After configuring a valid local SQL Server connection, apply the available Entity Framework migrations:

```powershell
dotnet ef database update `
  --project .\InventoryManagement.API\InventoryManagement.API.csproj `
  --startup-project .\InventoryManagement.API\InventoryManagement.API.csproj
```

If the Entity Framework CLI is not installed:

```powershell
dotnet tool install --global dotnet-ef
```

### 5. Run the API

```powershell
dotnet run --project .\InventoryManagement.API\InventoryManagement.API.csproj --urls "http://localhost:5259"
```

The local API will be available at:

```text
http://localhost:5259
```

## Running Tests

The solution includes unit and integration tests using xUnit.

Run the test project with:

```powershell
dotnet test .\InventoryManagement.Tests\InventoryManagement.Tests.csproj
```

The test project uses SQLite and ASP.NET Core integration testing tools.

## Deployment

The backend is hosted on Microsoft Azure App Service.

Production configuration is managed separately from the source code using application settings.

The deployed API works with the React frontend hosted through Azure Static Web Apps.

## Related Repository

**Frontend:** https://github.com/Vutomimk/inventory-management-frontend

## Project Purpose

This project demonstrates practical backend development skills, including:

- REST API design and development.
- Layered application architecture.
- Database modelling and persistence.
- Authentication and authorisation.
- Inventory and stock management logic.
- Automated testing.
- Cloud deployment and configuration.
- Integration between frontend and backend systems.

---

Developed as a full-stack inventory management portfolio project.
