# API Documentation

Swagger is enabled in `FinanceBilling.API` and is available at `/swagger` when the API runs.

## Authentication

`POST /api/auth/login`

Request values:

- `email`
- `password`

Response:

- JWT bearer token

## Customers

- `GET /api/customer`
- `GET /api/customer/{id}`
- `POST /api/customer`
- `PUT /api/customer/{id}`
- `DELETE /api/customer/{id}`

## Invoices

- `GET /api/invoice`
- `GET /api/invoice/{id}`
- `POST /api/invoice`
- `PUT /api/invoice/{id}`
- `DELETE /api/invoice/{id}`

## Payments

- `GET /api/payment`
- `GET /api/payment/{id}`
- `POST /api/payment`

## Dashboard

- `GET /api/dashboard`
- `GET /api/dashboard/revenue-summary`
