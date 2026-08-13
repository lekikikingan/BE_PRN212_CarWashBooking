# SwiftWash

A backend REST API for an automated car wash booking system, built with ASP.NET Core 8.0. The system allows customers to book appointments, make payments, earn reward points, and enables admins to manage services, customers, and transactions.

---

## Table of Contents

- [Features](#features)
- [Tech Stack](#tech-stack)
- [Quick Start](#quick-start)
  - [Prerequisites](#prerequisites)
  - [Installation](#installation)
- [Repository Structure](#repository-structure)
  - [Architecture Overview](#architecture-overview)
  - [Database Schema](#database-schema)
  - [API Endpoints](#api-endpoints)
  - [Authentication](#authentication)
  - [Environment Variables](#environment-variables)
- [Default Test Accounts](#default-test-accounts)
- [Reward Points](#reward-points)
- [Response Format](#response-format)
- [Developer Checklist](#developer-checklist)

---

## Features

- Book car wash appointments with 24 fixed time slots (08:00–19:30, every 30 minutes)
- View booking history and cancel appointments (PendingPayment or Paid)
- Simulated payment with reward points accumulation (1 point = 1,000 VND)
- Service package management (create, update, activate/deactivate via soft delete)
- Admin: manage customers and transactions with advanced search filters
- Session-based authentication via cookie (HttpOnly, SameSite=Lax, expires after 8 hours)

---

## Tech Stack

| Technology | Version | Purpose |
|---|---|---|
| ASP.NET Core | 8.0 | Web framework |
| Entity Framework Core | 8.0 | ORM |
| SQL Server | - | Database |
| BCrypt.Net-Next | 4.2.0 | Password hashing |
| Swashbuckle (Swagger) | 6.6.2 | API documentation |
| Portable.BouncyCastle | 1.9.0 | Cryptography support |

---

## Quick Start

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (local or remote)

### Installation

**1. Clone the repository**
```bash
git clone <repository-url>
cd BE_PRN212_CarWashBooking/CarWashBooking
```

**2. Configure the connection string**

Copy the example config and update it:
```bash
cp appsettings.example.json appsettings.json
```

In `appsettings.json`, update `Server` to match your SQL Server instance name:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=CarWashDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

**3. Run migrations**
```bash
dotnet ef database update
```

**4. Start the application**
```bash
dotnet run
```

**5. Access Swagger UI**

- HTTPS: `https://localhost:7001/swagger`
- HTTP: `http://localhost:5001/swagger`

> Seed data is automatically inserted on startup in the `Development` environment.

---

## Repository Structure

```
CarWashBooking/
├── Controllers/                  # HTTP request handlers
│   ├── AuthController.cs
│   ├── BookingController.cs
│   ├── PaymentController.cs
│   ├── ServicePackageController.cs
│   ├── ProfileController.cs
│   ├── AdminCustomerController.cs
│   └── AdminTransactionController.cs
├── Services/
│   ├── Interfaces/               # Service contracts
│   └── Implementations/          # Business logic
├── Models/
│   ├── Entities/                 # Database entity classes
│   ├── DTOs/                     # Data transfer objects
│   └── Common/                   # ApiResponse<T> wrapper
├── Data/
│   ├── CarWashDbContext.cs        # EF Core DbContext
│   └── DbInitializer.cs          # Database seeding
├── Auth/
│   └── SessionAuthHandler.cs     # Custom session authentication
├── Migrations/                   # EF Core migrations
├── Properties/
│   └── launchSettings.json
├── Program.cs
└── appsettings.json
```

### Architecture Overview

- **Service Layer Pattern**: Controllers delegate to Services; Services access the database via DbContext directly
- **Session-based Authentication**: No JWT; authentication via `session_id` cookie (HttpOnly)
- **Soft Delete**: ServicePackage uses an `IsActive` flag instead of hard deletion
- **Standardized Response**: All endpoints return `ApiResponse<T>` containing `success`, `statusCode`, `message`, `data`, and `errors`

### Database Schema

| Entity | Description | Key Fields |
|---|---|---|
| `Role` | User roles | Id, Name (`CUSTOMER` \| `ADMIN`) |
| `User` | System users | Id, FullName, Email, PasswordHash, Phone, RoleId, TotalPoints, LicensePlate, CreatedAt |
| `Session` | Login sessions | SessionId (64 chars), UserId, CreatedAt, ExpiresAt |
| `ServicePackage` | Car wash packages | Id, Name, Description, Price, RewardPoints, IsActive |
| `TimeSlot` | Time slots (08:00–19:30, 30 min intervals, 24 slots) | Id, SlotTime |
| `Booking` | Appointments | Id, CustomerId, PackageId, AppointmentDate, TimeSlotId, Status, AmountPaid, PointsUsed, PointsEarned, CreatedAt, PaidAt, CancelledAt, CompletedAt |

**Booking status flow:**
```
PendingPayment ──► Paid ──► Completed
       │            │
       └────────────┴──► Cancelled
```

### API Endpoints

| Endpoint | Method | Description | Auth |
|---|---|---|---|
| `/api/auth/signup` | POST | Register a new customer account | No |
| `/api/auth/login` | POST | Login | No |
| `/api/auth/logout` | POST | Logout | Yes |
| `/api/auth/profile` | PUT | Update user profile | Yes |
| `/api/profile` | GET | Get current user's profile | Yes |
| `/api/profile` | PUT | Update profile (name, email, phone, password) | Yes |
| `/api/bookings/timeslots` | GET | Get 24 time slots for a date (`?date=yyyy-MM-dd`) | CUSTOMER |
| `/api/bookings` | POST | Create a new booking | CUSTOMER |
| `/api/bookings` | GET | Get booking history | CUSTOMER |
| `/api/bookings/{id}/cancel` | POST | Cancel a booking (PendingPayment or Paid) | CUSTOMER |
| `/api/payments/reward-points` | GET | Get available reward points | CUSTOMER |
| `/api/payments/pay` | POST | Pay for a booking (optionally use reward points) | CUSTOMER |
| `/api/service-packages` | GET | Get all service packages | No |
| `/api/service-packages/{id}` | GET | Get package details | No |
| `/api/service-packages` | POST | Create a new package | No |
| `/api/service-packages/{id}` | PUT | Update a package | No |
| `/api/service-packages/{id}/deactivate` | PATCH | Deactivate a package (soft delete) | No |
| `/api/service-packages/{id}/activate` | PATCH | Reactivate a package | No |
| `/api/admin/customers` | GET | List customers with search & filter | ADMIN |
| `/api/admin/customers/{id}` | GET | Get customer details | ADMIN |
| `/api/admin/customers/{id}/bookings` | GET | Get a customer's booking history | ADMIN |
| `/api/admin/transactions` | GET | List transactions with search & filter | ADMIN |
| `/api/admin/transactions/{id}` | GET | Get transaction details | ADMIN |
| `/api/admin/transactions/{id}/complete` | PATCH | Mark booking as completed (Paid → Completed) | ADMIN |

Example Request (`POST /api/auth/login`):
```bash
curl -X POST http://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -c cookies.txt \
  -d '{"email": "nguyen.van.a@gmail.com", "password": "Customer@123"}'
```

Example Response:
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Login successful",
  "data": {
    "userId": 2,
    "fullName": "Nguyen Van A",
    "email": "nguyen.van.a@gmail.com",
    "role": "CUSTOMER"
  },
  "errors": null
}
```

### Authentication

Call `/api/auth/login` to receive a session cookie, then include it automatically in subsequent requests:

```bash
# Login — saves session_id cookie to cookies.txt
curl -X POST http://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -c cookies.txt \
  -d '{"email": "nguyen.van.a@gmail.com", "password": "Customer@123"}'

# Use session cookie in subsequent requests
curl http://localhost:5001/api/profile \
  -b cookies.txt
```

The session cookie (`session_id`) is HttpOnly and expires after **8 hours**. Roles are enforced server-side — endpoints marked `CUSTOMER` or `ADMIN` return `401` if the role does not match.

### Environment Variables

Key settings in `appsettings.json`:

| Key | Example Value | Description |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `Server=localhost\\SQLEXPRESS;Database=CarWashDB;Trusted_Connection=True;TrustServerCertificate=True` | SQL Server connection string |
| `Logging:LogLevel:Default` | `Information` | Default log level |
| `AllowedHosts` | `*` | Allowed request hosts |

---

## Default Test Accounts

| Role | Email | Password |
|---|---|---|
| Admin | `admin@autowash.com` | `Admin@123` |
| Customer | `nguyen.van.a@gmail.com` | `Customer@123` |

---

## Reward Points

- Earning: points are awarded on successful payment based on the package's `RewardPoints` value
- Redemption rate: **1 point = 1,000 VND**
- Constraints: points used cannot exceed available balance or the package price
- Formula: `TotalPoints = TotalPoints - PointsUsed + PointsEarned`

---

## Response Format

All endpoints return a standardized `ApiResponse<T>` structure:

**Success:**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Success",
  "data": { },
  "errors": null
}
```

**Error:**
```json
{
  "success": false,
  "statusCode": 400,
  "message": "Error description",
  "data": null,
  "errors": ["Detailed error 1", "Detailed error 2"]
}
```

---

## Developer Checklist

- [ ] Authentication (signup/login/logout) works end-to-end
- [ ] Core endpoints (booking, payment, service packages) return correct results — verified with Swagger
- [ ] Database seeds (`DbInitializer`) load without errors on a clean start
- [ ] `appsettings.json` connection string is updated for the target environment before running
- [ ] Swagger UI is accessible at `/swagger` in Development mode
