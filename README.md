# Finance & Billing Analytics Platform

A web-based financial management system built with **ASP.NET Core 8**, **SQL Server**, and **Entity Framework Core** using **Clean Architecture** (Onion Architecture) guidelines.

---

## 1. System Architecture

The project separates concerns by dividing the codebase into independent layers under the `src/` directory. The user interface communicates with the data store via a REST API backend.

```mermaid
graph LR
    Screen["The Screen (Frontend MVC Portal)"] -->|1. Requests billing details| Brain["The Brain (Backend Web API)"]
    Brain -->|2. Reads or saves records| Memory[("The Memory (SQL Database)")]
```

### Layer Breakdown
* **FinanceBilling.Domain**: Core business entities (`Customer`, `Invoice`, `Payment`, `Notification`) and enums with no external dependencies.
* **FinanceBilling.Application**: Service interfaces, DTOs, AutoMapper mapping profiles, validators, and core business services.
* **FinanceBilling.Infrastructure**: EF Core `DbContext` database mapping, Fluent API configurations, generic/specialized repositories, Identity tables, and JWT token generators.
* **FinanceBilling.API**: REST endpoints for authentication, client profiles, invoices, payments, and dashboards.
* **FinanceBilling.Web**: The frontend Razor MVC application. Uses `HttpClient` with cookie tokens to query the API and hosts a SignalR hub.

---

## 2. Directory Structure

```text
FinanceBillingAnalytics/
├── database/                           # SQL schema definition and seed scripts
├── docker/                             # Dockerfiles and Compose configurations
├── tests/                              # Unit testing project (xUnit)
└── src/                                # Project Source Code
    ├── FinanceBilling.Domain/          # Domain Models & Core Enums
    ├── FinanceBilling.Application/     # Logic services, DTOs, and Validators
    ├── FinanceBilling.Infrastructure/  # DbContext, Configurations, and Identity
    ├── FinanceBilling.API/             # REST Controllers & Middleware
    └── FinanceBilling.Web/             # MVC Views, Controllers, and Frontend Assets
```

---

## 3. Database Schema & Relationships (ERD)

The relational schema is configured using the EF Core Fluent API in the infrastructure layer.

```mermaid
erDiagram
    Customers ||--o{ Invoices : "has many (1:N)"
    Invoices ||--o{ Payments : "receives (1:N)"

    Customers {
        int Id PK
        string CustomerCode
        string Name
        string Email
        int Type "1=Individual, 2=Organization"
    }
    Invoices {
        int Id PK
        string InvoiceNumber
        decimal Amount
        int Status "1=Pending, 2=PartiallyPaid, 3=Paid"
        int CustomerId FK
    }
    Payments {
        int Id PK
        int InvoiceId FK
        decimal AmountPaid
        datetime PaymentDate
    }
```

### Relational Behaviors
* **Customer to Invoices (1:N)**: Deleting a customer is restricted (`DeleteBehavior.Restrict`) if they possess billing invoices, protecting financial transaction histories. Soft deletion (`IsDeleted = 1`) is used instead.
* **Invoice to Payments (1:N)**: Logged payments update outstanding balances. If payments equal the invoice total, the status is set to `Paid`; otherwise, it changes to `PartiallyPaid`.
* **Logical Security Link**: Customer logins are mapped to the `Customers` table by matching the authenticated `Email` string, ensuring B2C clients can only access their personal billing records.

---

## 4. Key Platform Features

### 4.1 Client Classification
Customers are divided into **Individuals** (retail clients) and **Organizations** (corporate clients) using the `Type` field. The Web UI renders individuals with a blue badge and organizations with a purple badge.

### 4.2 Payment Validation
The payment service checks that a new payment amount does not exceed the outstanding balance of the target invoice, preventing overpayment errors.

### 4.3 Portal Segregation
Strict email routing rules are enforced at login:
* **System Staff (Admins, Managers, Accountants)**: Must use an email ending in `@finance.com` to access the main administrative dashboard.
* **Retail Customers**: Must use an email ending in `@gmail.com`, which redirects them to a restricted client portal showing only their invoices.

### 4.4 Autocomplete Search & SignalR Alerts
* **Global Search Box**: Autocomplete input in the header for instant navigation to client detail pages and specific invoices.
* **Real-time Notifications**: Uses SignalR websockets to broadcast alerts and play an audio warning on manager dashboards when payments are logged.

---

## 5. Setup & Running the Project

### Docker Desktop (Recommended)
You can launch the entire containerized stack (SQL Server database, REST API, and MVC frontend) with a single command from the project root:

```bash
docker compose -f docker/docker-compose.yml up --build -d
```

* **Web UI Portal**: `http://localhost:5077` (Default Admin: `admin@finance.com` / Password: `Admin@123`)
* **API Swagger View**: `http://localhost:5176/swagger`

### Local Command Line
To run the services without Docker (requires local SQL Server configuration in `appsettings.json`):

```bash
# Start API (Backend)
dotnet run --project src/FinanceBilling.API/FinanceBilling.API.csproj

# Start Web (Frontend)
dotnet run --project src/FinanceBilling.Web/FinanceBilling.Web.csproj
```

---

## 6. Project Deliverables

Detailed project guides and documents are available:
* **Printable Technical Guide (PDF)**: [Capstone_Project_Documentation.pdf](./Capstone_Project_Documentation.pdf)
* **Markdown Technical Guide**: [Capstone_Project_Documentation.md](./Capstone_Project_Documentation.md)
