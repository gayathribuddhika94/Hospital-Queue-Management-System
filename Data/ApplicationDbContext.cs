using HealthcareApp.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthcareApp.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<ApplicationUser> Users { get; set; }
        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<DoctorSchedule> DoctorSchedules { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<QueueEntry> QueueEntries { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ApplicationUser>()
                .HasIndex(e => e.Email).IsUnique();

            modelBuilder.Entity<Doctor>()
                .HasOne(d => d.User)
                .WithOne(u => u.DoctorProfile)
                .HasForeignKey<Doctor>(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Patient)
                .WithMany(u => u.PatientAppointments)
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<QueueEntry>()
                .HasOne(q => q.Appointment)
                .WithOne(a => a.QueueEntry)
                .HasForeignKey<QueueEntry>(q => q.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── Seed Data ──────────────────────────────────────────────────

            var adminHash = BCrypt.Net.BCrypt.HashPassword("Admin@123");
            var doctorHash = BCrypt.Net.BCrypt.HashPassword("Doctor@123");
            var patientHash = BCrypt.Net.BCrypt.HashPassword("Patient@123");

            modelBuilder.Entity<ApplicationUser>().HasData(
                new ApplicationUser
                {
                    Id = 1, FullName = "System Administrator", Email = "admin@healthcare.com",
                    PasswordHash = adminHash, Role = "Admin", Gender = "Male",
                    DateOfBirth = new DateTime(1980, 1, 1), IsActive = true,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new ApplicationUser
                {
                    Id = 2, FullName = "Dr. Sarah Johnson", Email = "doctor@healthcare.com",
                    PasswordHash = doctorHash, Role = "Doctor", Gender = "Female",
                    PhoneNumber = "555-0100", DateOfBirth = new DateTime(1975, 6, 15),
                    IsActive = true, CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new ApplicationUser
                {
                    Id = 3, FullName = "John Patient", Email = "patient@healthcare.com",
                    PasswordHash = patientHash, Role = "Patient", Gender = "Male",
                    PhoneNumber = "555-0200", DateOfBirth = new DateTime(1990, 3, 22),
                    IsActive = true, CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );

            modelBuilder.Entity<Doctor>().HasData(new Doctor
            {
                Id = 1, UserId = 2, Specialization = "General Practice",
                LicenseNumber = "MD-123456",
                Biography = "Experienced GP with 15+ years of clinical practice, specializing in preventive care and chronic disease management.",
                ConsultationDurationMinutes = 30, ConsultationFee = 150.00m, IsAvailable = true
            });

            // Doctor schedules Mon-Fri 9am-5pm
            var schedules = new List<DoctorSchedule>();
            int sid = 1;
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                                        DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                schedules.Add(new DoctorSchedule
                {
                    Id = sid++, DoctorId = 1, DayOfWeek = day,
                    StartTime = new TimeSpan(9, 0, 0),
                    EndTime = new TimeSpan(17, 0, 0),
                    SlotDurationMinutes = 30, IsActive = true
                });
            }
            modelBuilder.Entity<DoctorSchedule>().HasData(schedules);
        }
    }
}
