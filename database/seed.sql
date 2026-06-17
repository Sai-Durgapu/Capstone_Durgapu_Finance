INSERT INTO Customers (CustomerCode, Name, Email, Phone, Address)
VALUES
('CUST-001', 'Acme Finance Ltd', 'billing@acme.example', '9876543210', 'Bengaluru'),
('CUST-002', 'Northwind Services', 'accounts@northwind.example', '9876501234', 'Hyderabad');

INSERT INTO Invoices (InvoiceNumber, InvoiceDate, DueDate, Amount, Status, CustomerId)
VALUES
('INV-2026-001', '2026-06-01', '2026-06-30', 25000.00, 1, 1),
('INV-2026-002', '2026-06-03', '2026-07-03', 18000.00, 2, 2);

INSERT INTO Payments (InvoiceId, AmountPaid, PaymentDate, TransactionReference, PaymentMethod)
VALUES
(2, 9000.00, '2026-06-10', 'TXN-DEMO-001', 'Bank Transfer');
