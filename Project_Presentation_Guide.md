# 📊 Executive Presentation Guide: Finance Billing Analytics Platform

This guide is formatted as a presentation slide deck to help you explain the system architecture, database relationships, and key flows to your supervisor/reviewer.

---

````carousel
# Slide 1: High-Level System Architecture

We can think of this application as having three main parts: the **Screen**, the **Brain**, and the **Memory**.

```mermaid
graph LR
    Screen["The Screen (Frontend MVC Portal)"] -->|1. Asks for billing details| Brain["The Brain (Backend Web API)"]
    Brain -->|2. Reads or saves records| Memory[("The Memory (SQL Database)")]
```


### Explaining the Architecture Simply:
1. **The Screen (Web Portal)**: This is what the user sees on their computer. They click buttons, view charts, and fill out forms.
2. **The Brain (Web API & Logic)**: This does all the calculations. It computes invoice balances, checks credentials, and updates billing statuses.
3. **The Memory (SQL Server)**: This is where everything is saved. It holds all customer info, invoices, and payment history securely.
<!-- slide -->
# Slide 2: Database Relationships (ERD)

The database matches the three key things in a billing system: **Customers**, their **Invoices**, and the **Payments** they make.

```mermaid
erDiagram
    Customers ||--o{ Invoices : "has (1:N)"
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

### Key Talking Points for Relationships:
* **Customers & Invoices**: A customer can have many invoices, but each invoice belongs to only one customer.
* **Invoices & Payments**: An invoice can receive multiple payments until the full amount is paid.
* **Security rules**: A customer can only see their own invoices based on the email address they logged in with.
<!-- slide -->
# Slide 3: The Payment Processing Flow

This flowchart shows exactly what happens behind the scenes when a user logs a payment for a bill.

```text
[ User clicks Submit Payment on Screen ]
                    │
                    ▼
[ Brain checks if the payment amount is correct ]
                    │
                    ▼
[ Brain saves the payment to the Database Memory ]
                    │
                    ▼
[ Brain updates the invoice status to 'Paid' ]
```

### Key Talking Points for Payment Flow:
* **Validation**: The system checks that the payment doesn't exceed the invoice balance before saving it.
* **Real-time broadcast**: As soon as a payment is saved, the brain plays a sound notification and displays a popup alert on the manager's screen.
<!-- slide -->
# Slide 4: User Portal & Role Segregation

Access is automatically split using the user's email domain:

```text
               ┌── Staff (@finance.com) ──> Full access to admin panels, invoicing, and analytics.
[ Login Page ] ┤
               └── Customers (@gmail.com) ──> Auto-redirected to personal invoices and payment history only.
```

### Key Talking Points for Segregation:
* **Staff**: Logins ending in `@finance.com` can create invoices, manage clients, and view financial graphs.
* **Customers**: Logins ending in `@gmail.com` can only view and pay their own personal bills.
<!-- slide -->
# Slide 5: Business Value of this Structure

Why this architectural pattern is chosen for the capstone project:

| Architectural Choice | Practical Benefit |
| :--- | :--- |
| **Separated Frontend & API** | Allows building a mobile application (e.g. Flutter/React Native) in the future without rewriting the backend code. |
| **Onion Dependency Flow** | Makes unit testing simple. We can mock repository interfaces to test payment math without calling a real SQL database. |
| **Soft Delete (`IsDeleted`)** | Ensures that even if a client profile is deactivated, historical revenue records remain in the database for tax and auditing. |
| **Flexible Configurations** | Sets constraints (like decimal precision or string length) in C# instead of hardcoding database triggers. |
````
