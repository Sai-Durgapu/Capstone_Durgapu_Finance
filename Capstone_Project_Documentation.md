# Developer Documentation: Finance & Billing Analytics Platform

This document describes the code architecture, directory structure, database relationships, and key business logic rules of the Finance & Billing Analytics Platform.

---

## 1. System Architecture

The project is structured using Clean Architecture (Onion Architecture). The code is separated into five projects under the `src` directory, isolating core database entities and business logic from the HTTP API and the MVC web front-end.

```mermaid
graph LR
    Screen["The Screen (Frontend MVC Portal)"] -->|1. Requests billing details| Brain["The Brain (Backend Web API)"]
    Brain -->|2. Reads or saves records| Memory[("The Memory (SQL Database)")]
```




### Layer Breakdown
* **FinanceBilling.Domain**: Contains the core database tables represented as C# entity classes (`Customer`, `Invoice`, `Payment`, `Notification`) and system enums. It has zero external dependencies.
* **FinanceBilling.Application**: Contains the business logic contracts (service interfaces), DTOs mapping API payloads, and FluentValidation classes for checking user input.
* **FinanceBilling.Infrastructure**: Contains Entity Framework Core configuration mapping C# properties to database columns, generic and specialized repositories, security services (JWT generator), and the Identity database user tables.
* **FinanceBilling.API**: Exposes REST endpoints used by the frontend. It handles JWT authentication validation and returns JSON data.
* **FinanceBilling.Web**: The MVC frontend user interface. It logs users in using cookie authentication, makes backend API requests using `HttpClient`, renders Razor HTML views, and hosts the SignalR notification hub.

---

## 2. Directory Structure

A clean overview of the workspace directories and files:

```text
FinanceBillingAnalytics/
├── database/                           # Raw SQL schema setup and seed scripts
│   ├── schema.sql                      # SQL table definitions
│   └── seed.sql                        # Default mock data scripts
├── docker/                             # Deployment files
│   ├── Dockerfile                      # API build script
│   ├── Dockerfile.Web                  # Web UI build script
│   └── docker-compose.yml              # DB, API, and Web UI stack orchestrator
├── tests/
│   └── FinanceBilling.UnitTests/       # Unit tests verifying payment balance arithmetic
└── src/                                # Project Source Code
    ├── FinanceBilling.Domain/          # Core models (Entities, Enums, Exceptions)
    ├── FinanceBilling.Application/     # Logic services, DTOs, Mappings, and Validators
    ├── FinanceBilling.Infrastructure/  # DbContext, Repository classes, migrations, and Identity
    ├── FinanceBilling.API/             # Controllers, program startup middleware, and settings
    └── FinanceBilling.Web/             # Controllers, Models, Razor Views, Hubs, and css/js assets
```

---

## 3. Database Schema & Relationships (ERD)

The database schema is managed via Entity Framework Core Migrations. The tables are configured using the Fluent API in the infrastructure configurations.

```mermaid
erDiagram
    Customers ||--o{ Invoices : "has many (1:N)"
    Invoices ||--o{ Payments : "receives (1:N)"

    Customers {
        int Id PK
        string CustomerCode "NVARCHAR(50)"
        string Name "NVARCHAR(100)"
        string Email "NVARCHAR(100)"
        string Phone "NVARCHAR(20)"
        string Address "NVARCHAR(250)"
        int Type "1=Individual, 2=Organization"
        datetime2 CreatedDate
        bit IsDeleted
    }
    Invoices {
        int Id PK
        string InvoiceNumber "NVARCHAR(100)"
        datetime2 InvoiceDate
        datetime2 DueDate
        decimal Amount "DECIMAL(18,2)"
        int Status "1=Pending, 2=PartiallyPaid, 3=Paid"
        int CustomerId FK
        bit IsDeleted
    }
    Payments {
        int Id PK
        int InvoiceId FK
        decimal AmountPaid "DECIMAL(18,2)"
        datetime2 PaymentDate
        string TransactionReference "NVARCHAR(100)"
        string PaymentMethod "NVARCHAR(50)"
        bit IsDeleted
    }
```

### Relational Mapping Configurations (Fluent API)

* **Customer to Invoices (1:N)**: Configured in `CustomerConfiguration.cs`. We use `DeleteBehavior.Restrict` to prevent deleting customers that have associated invoices.
  ```csharp
  builder.HasMany(x => x.Invoices)
      .WithOne(x => x.Customer)
      .HasForeignKey(x => x.CustomerId)
      .OnDelete(DeleteBehavior.Restrict);
  ```
* **Invoice to Payments (1:N)**: Configured in `InvoiceConfiguration.cs`. An invoice contains many payments. Summing the payment amounts updates the invoice status.
  ```csharp
  builder.HasMany(x => x.Payments)
      .WithOne(x => x.Invoice)
      .HasForeignKey(x => x.InvoiceId);
  ```
* **Logical Portal Link**: The `AspNetUsers` login table links to the `Customers` table by matching the `Email` string. This allows B2C clients logging in with `@gmail.com` addresses to view only their own invoices.

---

## 4. Key Business Logic Rules & Code Implementations

### 4.1 Client Classification
Customers are divided into **Individuals** (retail clients) and **Organizations** (corporate clients) using the `Type` field. In the Web portal, this classification is visually distinct:
* **Individuals** display a blue badge.
* **Organizations** display a purple badge.

### 4.2 Payment Validation & Status Updates
When logging a payment, the application runs checks in `PaymentService.cs` to prevent overpaying and automatically adjust the status:
1. It sums all existing payments for the invoice.
2. It verifies that the new payment does not exceed the remaining unpaid balance.
3. It recalculates the status: if the sum equals the invoice total, the status changes to `Paid`; otherwise, it is set to `PartiallyPaid`.

```csharp
// Path: src/FinanceBilling.Application/Services/PaymentService.cs
var existingPayments = invoice.Payments
    .Where(p => !p.IsDeleted)
    .Sum(p => p.AmountPaid);

if (existingPayments + dto.AmountPaid > invoice.Amount)
{
    throw new BusinessException("Payment amount exceeds invoice balance.");
}

var totalPaid = existingPayments + dto.AmountPaid;
invoice.Status = totalPaid == invoice.Amount
    ? InvoiceStatus.Paid
    : InvoiceStatus.PartiallyPaid;
```

### 4.3 Portal Security Segregation
We enforce strict email routing rules to prevent security overlaps:
* **Staff Accounts (Admin, Manager, Accountant)**: Must log in with an email ending in `@finance.com`.
* **Client Accounts**: Must log in with an email ending in `@gmail.com`. They are restricted to a customer portal dashboard showing only their personal invoices and payments.

### 4.4 Real-time SignalR Alerts & Search
* **SignalR Socket**: In `PaymentService.cs`, successful payments invoke SignalR calls to broadcast a transaction alert. The dashboard displays a popup notification and plays an audio warning to accountants or managers.
* **Autocomplete Search**: The global search bar in the header triggers local JS arrays loaded dynamically, allowing instant navigation to client detail pages and specific invoices.

---

## 5. Technology Stack

* **Back-End**: ASP.NET Core 8 Web API, Entity Framework Core 8, JWT Authentication
* **Front-End**: ASP.NET Core MVC (Razor), Bootstrap 5, SignalR Websockets, JavaScript
* **Database**: Microsoft SQL Server
* **Containers**: Docker, Docker Compose

---

## 6. Execution Commands

### Local Command Line
To run the services without Docker (using local SQL Express or LocalDB):
```bash
# Start API (Backend)
dotnet run --project src/FinanceBilling.API/FinanceBilling.API.csproj

# Start Web (Frontend)
dotnet run --project src/FinanceBilling.Web/FinanceBilling.Web.csproj
```

### Docker Compose
To build and run the entire stack (Database, Web API, and Web UI frontend) containerized:
```bash
docker compose -f docker/docker-compose.yml up --build -d
```
* **Web UI Portal**: `http://localhost:5077` (Default Admin: `admin@finance.com` / Password: `Admin@123`)
* **API Swagger View**: `http://localhost:5176/swagger`
