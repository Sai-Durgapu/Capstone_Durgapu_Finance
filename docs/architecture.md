# Architecture

Finance Billing Analytics follows a layered ASP.NET Core architecture.

```mermaid
flowchart TD
    Browser["MVC Razor UI"] --> API["ASP.NET Core Web API"]
    API --> Application["Application Services and DTOs"]
    Application --> Repositories["Repository Abstractions"]
    Repositories --> Infrastructure["EF Core Repositories"]
    Infrastructure --> Database["SQL Server"]
    API --> Auth["JWT Authentication and Identity"]
```

## Layers

- Domain: entities, enums, and business exceptions.
- Application: DTOs, validators, service interfaces, repository abstractions, and business services.
- Infrastructure: EF Core DbContext, Identity, repository implementations, migrations, and JWT generation.
- API: REST controllers, middleware, Swagger, authentication, and authorization pipeline.
- Web: ASP.NET Core MVC/Razor UI for operational workflows.

## Business Rules

- Customers are soft deleted through `IsDeleted`.
- New invoices start in `Pending` status.
- Payments cannot exceed invoice balance.
- Invoice status changes to `PartiallyPaid` or `Paid` when payments are recorded.
- Dashboard revenue is calculated from active invoices and payments.
