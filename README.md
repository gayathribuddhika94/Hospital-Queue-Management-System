# 🏥 MediCare — Healthcare Appointment & Queue Management

Full-stack ASP.NET Core 8 MVC application with JWT authentication, Razor Views, and SQL Server.

---

## 🚀 Quick Start

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server (Express, LocalDB, or full) OR Azure SQL
- Visual Studio 2022 / VS Code

---

### 1. Configure Database

Edit `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=HealthcareDB;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Jwt": {
    "SecretKey": "YourSuperSecretKeyAtLeast32CharsLong!@#",
    "Issuer": "HealthcareApp",
    "Audience": "HealthcareAppUsers"
  }
}
```

For **LocalDB**, use:
```
Server=(localdb)\\mssqllocaldb;Database=HealthcareDB;Trusted_Connection=True
```

---

### 2. Run EF Migrations

```bash
cd HealthcareApp
dotnet restore
dotnet ef migrations add InitialCreate
dotnet ef database update
```

> The app also auto-migrates on startup in development mode.

Alternatively, run `database_setup.sql` manually in SQL Server Management Studio.

---

### 3. Run the App

```bash
dotnet run
```

Open: `https://localhost:5001`

---

## 🔐 Demo Credentials

| Role    | Email                      | Password     |
|---------|---------------------------|--------------|
| Admin   | admin@healthcare.com       | Admin@123    |
| Doctor  | doctor@healthcare.com      | Doctor@123   |
| Patient | patient@healthcare.com     | Patient@123  |

---

## 📁 Project Structure

```
HealthcareApp/
├── Controllers/
│   ├── AccountController.cs      # Registration, Login, JWT
│   ├── AppointmentsController.cs # Booking, details, cancel
│   ├── DoctorsController.cs      # Profiles, schedule management
│   ├── QueueController.cs        # Queue management
│   ├── AdminController.cs        # Dashboard, users, reports
│   └── HomeController.cs
├── Models/
│   └── Models.cs                 # All EF domain models
├── ViewModels/
│   └── ViewModels.cs             # All view models
├── Services/
│   ├── JwtService.cs             # JWT generation/validation
│   └── AppointmentService.cs     # Business logic
├── Data/
│   └── ApplicationDbContext.cs   # EF context + seed data
├── Views/
│   ├── Account/   Login, Register
│   ├── Appointments/ Index, Book, Details
│   ├── Doctors/   Index, Profile
│   ├── Queue/     Index, SelectDoctor
│   └── Admin/     Index, Users, Appointments, CreateDoctor
├── wwwroot/
│   ├── css/site.css
│   └── js/site.js
├── Program.cs
├── appsettings.json
└── database_setup.sql
```

---

## ✨ Features

### 🧑‍⚕️ Patient
- Register & login with JWT cookie auth
- Browse available doctors
- Book appointments with real-time slot availability (AJAX)
- View appointment history, status, and queue position
- Cancel upcoming appointments

### 👨‍⚕️ Doctor
- View today's appointments
- Check-in patients and manage queue
- Update appointment notes & prescriptions
- Manage working schedule (add/remove day slots)
- Toggle availability status

### 🔑 Admin
- Dashboard with KPIs (patients, doctors, today's appointments)
- Create doctor accounts
- Manage all users (activate/deactivate)
- View & filter all appointments
- Access queue for any doctor

### 🔐 Authentication / Security
- **JWT tokens** stored in HttpOnly cookies
- **Cookie authentication** for Razor view compatibility
- **BCrypt** password hashing
- **Role-based authorization** (Patient / Doctor / Admin)
- Anti-forgery tokens on all POST forms

---

## 🗄️ Database Schema

```
Users ──────────────── Doctors ─────── DoctorSchedules
  │                       │
  └── PatientAppointments ┘
           │
      Appointments ────── QueueEntries
           │
      Notifications
```

---

## 🛠️ Tech Stack

| Layer       | Technology                              |
|-------------|----------------------------------------|
| Framework   | ASP.NET Core 8 MVC                     |
| Frontend    | Razor Views, Bootstrap 5, Font Awesome |
| Auth        | JWT Bearer + Cookie Authentication     |
| ORM         | Entity Framework Core 8                |
| Database    | SQL Server / LocalDB                   |
| Passwords   | BCrypt.Net-Next                        |
