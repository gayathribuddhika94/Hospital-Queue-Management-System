using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HealthcareApp.Models
{
    public class ApplicationUser
    {
        [Key] public int Id { get; set; }
        [Required, MaxLength(100)] public string FullName { get; set; } = string.Empty;
        [Required, EmailAddress, MaxLength(200)] public string Email { get; set; } = string.Empty;
        [Required] public string PasswordHash { get; set; } = string.Empty;
        [MaxLength(20)] public string? PhoneNumber { get; set; }
        [MaxLength(20)] public string Role { get; set; } = "Patient";
        public DateTime DateOfBirth { get; set; }
        [MaxLength(10)] public string? Gender { get; set; }
        [MaxLength(500)] public string? Address { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;

        public Doctor? DoctorProfile { get; set; }
        public ICollection<Appointment> PatientAppointments { get; set; } = new List<Appointment>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }

    public class Doctor
    {
        [Key] public int Id { get; set; }
        public int UserId { get; set; }
        [ForeignKey("UserId")] public ApplicationUser User { get; set; } = null!;
        [Required, MaxLength(200)] public string Specialization { get; set; } = string.Empty;
        [MaxLength(100)] public string? LicenseNumber { get; set; }
        [MaxLength(1000)] public string? Biography { get; set; }
        public int ConsultationDurationMinutes { get; set; } = 30;
        [Column(TypeName = "decimal(10,2)")] public decimal ConsultationFee { get; set; }
        public bool IsAvailable { get; set; } = true;

        public ICollection<DoctorSchedule> Schedules { get; set; } = new List<DoctorSchedule>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }

    public class DoctorSchedule
    {
        [Key] public int Id { get; set; }
        public int DoctorId { get; set; }
        [ForeignKey("DoctorId")] public Doctor Doctor { get; set; } = null!;
        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int SlotDurationMinutes { get; set; } = 30;
        public bool IsActive { get; set; } = true;
    }

    public class Appointment
    {
        [Key] public int Id { get; set; }
        public int PatientId { get; set; }
        [ForeignKey("PatientId")] public ApplicationUser Patient { get; set; } = null!;
        public int DoctorId { get; set; }
        [ForeignKey("DoctorId")] public Doctor Doctor { get; set; } = null!;
        public DateTime AppointmentDateTime { get; set; }
        [MaxLength(500)] public string? Reason { get; set; }
        [MaxLength(50)] public string Status { get; set; } = "Scheduled";
        public int? QueueNumber { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CompletedTime { get; set; }
        [MaxLength(2000)] public string? Notes { get; set; }
        [MaxLength(2000)] public string? Prescription { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public QueueEntry? QueueEntry { get; set; }
    }

    public class QueueEntry
    {
        [Key] public int Id { get; set; }
        public int AppointmentId { get; set; }
        [ForeignKey("AppointmentId")] public Appointment Appointment { get; set; } = null!;
        public int QueuePosition { get; set; }
        public DateTime QueueDate { get; set; } = DateTime.Today;
        [MaxLength(50)] public string Status { get; set; } = "Waiting";
        public DateTime? CalledAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public int EstimatedWaitMinutes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class Notification
    {
        [Key] public int Id { get; set; }
        public int UserId { get; set; }
        [ForeignKey("UserId")] public ApplicationUser User { get; set; } = null!;
        [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
        [Required, MaxLength(1000)] public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; } = false;
        [MaxLength(30)] public string Type { get; set; } = "Info";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
