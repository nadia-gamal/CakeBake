# 🍰 CakeBake

**A full-stack online bakery, from browsing cakes to managing orders.**

CakeBake is an e-commerce web application built with **ASP.NET Core 8** and **Angular 22**. Customers can explore products, fill their cart and place orders, while admins run the whole store from a dedicated dashboard.

## ✨ Features

### For customers
- Registration with email OTP verification
- Secure login and password reset
- Product search, category filtering and pagination
- Shopping cart with live stock checks
- Checkout and order history
- Profile management with image upload
- Contact form

### For admins
- Dashboard with store statistics and notifications
- Product and category management
- Order tracking and status updates, with stock restored on cancellation
- Customer list and contact messages
- Admin profile settings

## 🔒 Security
- JWT authentication with role-based authorization
- Rate limiting on login, OTP and contact endpoints
- Account lockout after repeated failed logins
- Hashed OTP codes
- Secrets kept out of source control

## 🛠️ Tech Stack

| Layer | Technologies |
|---|---|
| Backend | ASP.NET Core 8 Web API, Entity Framework Core, Identity, Serilog |
| Frontend | Angular 22, TypeScript |
| Database | SQL Server |
| Services | Cloudinary (images), SMTP (email) |
| Testing | xUnit, Vitest |

## 📁 Project Structure

```text
CakeBake/
├── backend/
│   ├── CakeBake.Api/        # Controllers, middleware, startup
│   ├── CakeBake.Services/   # Business logic
│   └── CakeBake.Data/       # Models, DbContext, migrations
├── frontend/                # Angular application
└── tests/                   # Backend unit and integration tests
```

## 🚀 Getting Started

### Prerequisites
- .NET 8 SDK
- Node.js 22 LTS
- SQL Server
- A Cloudinary account and an email app password

### 1. Configure secrets

From `backend/CakeBake.Api`:

```powershell
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_SQL_SERVER_CONNECTION_STRING"
dotnet user-secrets set "Jwt:Key" "A_RANDOM_SECRET_AT_LEAST_32_CHARACTERS_LONG"
dotnet user-secrets set "Otp:HmacKey" "A_DIFFERENT_RANDOM_SECRET_AT_LEAST_32_CHARACTERS_LONG"
dotnet user-secrets set "EmailSettings:SenderEmail" "YOUR_SENDER_EMAIL"
dotnet user-secrets set "EmailSettings:Password" "YOUR_EMAIL_APP_PASSWORD"
dotnet user-secrets set "CloudinarySettings:CloudName" "YOUR_CLOUD_NAME"
dotnet user-secrets set "CloudinarySettings:ApiKey" "YOUR_CLOUDINARY_API_KEY"
dotnet user-secrets set "CloudinarySettings:ApiSecret" "YOUR_CLOUDINARY_API_SECRET"
dotnet user-secrets set "AdminSettings:Password" "A_STRONG_ADMIN_PASSWORD"
```

### 2. Run the backend

From the repository root:

```powershell
dotnet restore
dotnet tool install --global dotnet-ef --version 8.*
dotnet ef database update --project backend/CakeBake.Data --startup-project backend/CakeBake.Api
dotnet run --project backend/CakeBake.Api --launch-profile https
```

The API runs on `https://localhost:7241`, with Swagger available in development.

### 3. Run the frontend

```powershell
cd frontend
npm install
npm start
```

Open `http://localhost:4200`.

### Admin account
On first run, an admin account is created with the email `admin@cakebake.com` and your `AdminSettings:Password`.

## 🧪 Tests

```powershell
dotnet test              # backend
cd frontend; npm test    # frontend
```

Backend tests use an in-memory SQLite database and fake external services, so no setup is needed.