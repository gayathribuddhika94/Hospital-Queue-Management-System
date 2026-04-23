-- =====================================================================
-- Healthcare App - SQL Server Database Setup Script
-- Run this against your SQL Server instance if not using EF migrations
-- =====================================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'HealthcareDB')
    CREATE DATABASE HealthcareDB;
GO

USE HealthcareDB;
GO

-- ── Users ──────────────────────────────────────────────────────────────
CREATE TABLE Users (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    FullName        NVARCHAR(100)  NOT NULL,
    Email           NVARCHAR(200)  NOT NULL,
    PasswordHash    NVARCHAR(MAX)  NOT NULL,
    PhoneNumber     NVARCHAR(20)   NULL,
    Role            NVARCHAR(20)   NOT NULL DEFAULT 'Patient',
    DateOfBirth     DATETIME2      NOT NULL DEFAULT '1990-01-01',
    Gender          NVARCHAR(10)   NULL,
    Address         NVARCHAR(500)  NULL,
    CreatedAt       DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    IsActive        BIT            NOT NULL DEFAULT 1,
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);

-- ── Doctors ────────────────────────────────────────────────────────────
CREATE TABLE Doctors (
    Id                           INT IDENTITY(1,1) PRIMARY KEY,
    UserId                       INT            NOT NULL,
    Specialization               NVARCHAR(200)  NOT NULL,
    LicenseNumber                NVARCHAR(100)  NULL,
    Biography                    NVARCHAR(1000) NULL,
    ConsultationDurationMinutes  INT            NOT NULL DEFAULT 30,
    ConsultationFee              DECIMAL(10,2)  NOT NULL DEFAULT 0,
    IsAvailable                  BIT            NOT NULL DEFAULT 1,
    CONSTRAINT FK_Doctors_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

-- ── DoctorSchedules ────────────────────────────────────────────────────
CREATE TABLE DoctorSchedules (
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    DoctorId            INT  NOT NULL,
    DayOfWeek           INT  NOT NULL,  -- 0=Sunday...6=Saturday
    StartTime           TIME NOT NULL,
    EndTime             TIME NOT NULL,
    SlotDurationMinutes INT  NOT NULL DEFAULT 30,
    IsActive            BIT  NOT NULL DEFAULT 1,
    CONSTRAINT FK_DoctorSchedules_Doctors FOREIGN KEY (DoctorId) REFERENCES Doctors(Id) ON DELETE CASCADE
);

-- ── Appointments ───────────────────────────────────────────────────────
CREATE TABLE Appointments (
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    PatientId           INT            NOT NULL,
    DoctorId            INT            NOT NULL,
    AppointmentDateTime DATETIME2      NOT NULL,
    Reason              NVARCHAR(500)  NULL,
    Status              NVARCHAR(50)   NOT NULL DEFAULT 'Scheduled',
    QueueNumber         INT            NULL,
    CheckInTime         DATETIME2      NULL,
    CompletedTime       DATETIME2      NULL,
    Notes               NVARCHAR(2000) NULL,
    Prescription        NVARCHAR(2000) NULL,
    CreatedAt           DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_Appointments_Patient FOREIGN KEY (PatientId) REFERENCES Users(Id),
    CONSTRAINT FK_Appointments_Doctor  FOREIGN KEY (DoctorId)  REFERENCES Doctors(Id)
);

-- ── QueueEntries ───────────────────────────────────────────────────────
CREATE TABLE QueueEntries (
    Id                   INT IDENTITY(1,1) PRIMARY KEY,
    AppointmentId        INT       NOT NULL,
    QueuePosition        INT       NOT NULL,
    QueueDate            DATE      NOT NULL DEFAULT CAST(GETUTCDATE() AS DATE),
    Status               NVARCHAR(50) NOT NULL DEFAULT 'Waiting',
    CalledAt             DATETIME2 NULL,
    StartedAt            DATETIME2 NULL,
    EndedAt              DATETIME2 NULL,
    EstimatedWaitMinutes INT       NOT NULL DEFAULT 0,
    CreatedAt            DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_QueueEntries_Appointments FOREIGN KEY (AppointmentId) REFERENCES Appointments(Id) ON DELETE CASCADE,
    CONSTRAINT UQ_QueueEntries_AppointmentId UNIQUE (AppointmentId)
);

-- ── Notifications ──────────────────────────────────────────────────────
CREATE TABLE Notifications (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    UserId    INT            NOT NULL,
    Title     NVARCHAR(200)  NOT NULL,
    Message   NVARCHAR(1000) NOT NULL,
    IsRead    BIT            NOT NULL DEFAULT 0,
    Type      NVARCHAR(30)   NOT NULL DEFAULT 'Info',
    CreatedAt DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_Notifications_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

-- ── Indexes ────────────────────────────────────────────────────────────
CREATE INDEX IX_Appointments_PatientId         ON Appointments(PatientId);
CREATE INDEX IX_Appointments_DoctorId          ON Appointments(DoctorId);
CREATE INDEX IX_Appointments_DateTime          ON Appointments(AppointmentDateTime);
CREATE INDEX IX_QueueEntries_QueueDate         ON QueueEntries(QueueDate);
CREATE INDEX IX_DoctorSchedules_DoctorId       ON DoctorSchedules(DoctorId);

-- ── Seed Data ──────────────────────────────────────────────────────────
-- Passwords are BCrypt hashes. Plain-text: Admin@123, Doctor@123, Patient@123
-- Use the app to auto-seed or run EF migrations instead

PRINT 'Database setup complete!';
PRINT 'Use EF migrations (dotnet ef database update) for seeded data.';
GO
