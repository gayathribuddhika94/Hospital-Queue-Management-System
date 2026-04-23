using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using HealthcareApp.Models;

namespace HealthcareApp.ViewModels
{
    // ── Auth ─────────────────────────────────────────────────────────────────

    public class LoginViewModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }

    public class RegisterViewModel
    {
        [Required, MaxLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [MaxLength(20)]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [Required]
        [Display(Name = "Date of Birth")]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-25);

        [Required]
        public string Gender { get; set; } = string.Empty;
    }

    public class ChangePasswordViewModel
    {
        [Required, DataType(DataType.Password), Display(Name = "Current Password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), MinLength(8), Display(Name = "New Password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), Compare("NewPassword"), Display(Name = "Confirm New Password")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }

    // ── Appointment ──────────────────────────────────────────────────────────

    public class BookAppointmentViewModel
    {
        [Required, Display(Name = "Doctor")]
        public int DoctorId { get; set; }

        [Required, Display(Name = "Appointment Date")]
        [DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; } = DateTime.Today.AddDays(1);

        [Required, Display(Name = "Time Slot")]
        public string TimeSlot { get; set; } = string.Empty;

        [MaxLength(500), Display(Name = "Reason for Visit")]
        public string? Reason { get; set; }

        public List<DoctorSelectItem> AvailableDoctors { get; set; } = new();
        public List<string> AvailableTimeSlots { get; set; } = new();
    }

    public class DoctorSelectItem
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public decimal ConsultationFee { get; set; }
    }

    public class AppointmentListViewModel
    {
        public int Id { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public DateTime AppointmentDateTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? QueueNumber { get; set; }
        public string? Reason { get; set; }
        public string? QueueStatus { get; set; }
        public int? EstimatedWaitMinutes { get; set; }
    }

    public class AppointmentDetailViewModel : AppointmentListViewModel
    {
        public string? Notes { get; set; }
        public string? Prescription { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CompletedTime { get; set; }
    }

    public class UpdateAppointmentViewModel
    {
        public int Id { get; set; }
        [MaxLength(50)] public string Status { get; set; } = string.Empty;
        [MaxLength(2000)] public string? Notes { get; set; }
        [MaxLength(2000)] public string? Prescription { get; set; }
    }

    // ── Doctor ───────────────────────────────────────────────────────────────

    public class DoctorProfileViewModel
    {
        public int DoctorId { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        [Required, MaxLength(200)] public string Specialization { get; set; } = string.Empty;
        [MaxLength(100)] public string? LicenseNumber { get; set; }
        [MaxLength(1000)] public string? Biography { get; set; }
        public int ConsultationDurationMinutes { get; set; } = 30;
        [Column("decimal(10,2)")] public decimal ConsultationFee { get; set; }
        public bool IsAvailable { get; set; } = true;
        public List<ScheduleViewModel> Schedules { get; set; } = new();
    }

    public class ScheduleViewModel
    {
        public int Id { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        public string DayName => DayOfWeek.ToString();
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int SlotDurationMinutes { get; set; } = 30;
        public bool IsActive { get; set; } = true;
    }

    public class AddScheduleViewModel
    {
        public int DoctorId { get; set; }
        [Required] public DayOfWeek DayOfWeek { get; set; }
        [Required, DataType(DataType.Time)] public TimeSpan StartTime { get; set; }
        [Required, DataType(DataType.Time)] public TimeSpan EndTime { get; set; }
        public int SlotDurationMinutes { get; set; } = 30;
    }

    // ── Queue ────────────────────────────────────────────────────────────────

    public class QueueViewModel
    {
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public DateTime QueueDate { get; set; } = DateTime.Today;
        public List<QueueEntryViewModel> Entries { get; set; } = new();
        public int TotalWaiting => Entries.Count(e => e.Status == "Waiting");
        public int TotalInConsultation => Entries.Count(e => e.Status == "InConsultation");
        public int TotalCompleted => Entries.Count(e => e.Status == "Done");
    }

    public class QueueEntryViewModel
    {
        public int QueueEntryId { get; set; }
        public int AppointmentId { get; set; }
        public int QueuePosition { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public TimeSpan AppointmentTime { get; set; }
        public int EstimatedWaitMinutes { get; set; }
        public DateTime? CalledAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public string? Reason { get; set; }
    }

    // ── Admin ────────────────────────────────────────────────────────────────

    public class AdminDashboardViewModel
    {
        public int TotalPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int TodayAppointments { get; set; }
        public int PendingAppointments { get; set; }
        public int CompletedToday { get; set; }
        public int TotalAppointmentsAllTime { get; set; }
        public List<AppointmentListViewModel> RecentAppointments { get; set; } = new();
        public List<DoctorStatViewModel> DoctorStats { get; set; } = new();
    }

    public class DoctorStatViewModel
    {
        public string DoctorName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public int TodayAppointments { get; set; }
        public int TotalAppointments { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class UserManagementViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int AppointmentCount { get; set; }
    }

    public class CreateDoctorViewModel
    {
        [Required, MaxLength(100), Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [MaxLength(20), Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-35);
        public string Gender { get; set; } = "Male";

        [Required, MaxLength(200)]
        public string Specialization { get; set; } = string.Empty;

        [MaxLength(100), Display(Name = "License Number")]
        public string? LicenseNumber { get; set; }

        [MaxLength(1000)]
        public string? Biography { get; set; }

        [Display(Name = "Consultation Duration (min)")]
        public int ConsultationDurationMinutes { get; set; } = 30;

        [Display(Name = "Consultation Fee")]
        public decimal ConsultationFee { get; set; }
    }
}

    // ── Sprint 2: Reschedule ─────────────────────────────────────────────────
    public class RescheduleViewModel
    {
        public int      AppointmentId   { get; set; }
        public string   PatientName     { get; set; } = string.Empty;
        public string   DoctorName      { get; set; } = string.Empty;
        public string   Specialization  { get; set; } = string.Empty;
        public DateTime CurrentDateTime { get; set; }
        public string?  CurrentReason   { get; set; }

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Display(Name = "New Date")]
        public DateTime NewDate { get; set; } = DateTime.Today.AddDays(1);

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Display(Name = "New Time Slot")]
        public string NewTimeSlot { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.MaxLength(500)]
        [System.ComponentModel.DataAnnotations.Display(Name = "Reason for Rescheduling")]
        public string? RescheduleReason { get; set; }

        public int          DoctorId           { get; set; }
        public List<string> AvailableTimeSlots { get; set; } = new();
    }

    // ── Sprint 2: Analytics ──────────────────────────────────────────────────
    public class AnalyticsDashboardViewModel
    {
        public DateTime FromDate { get; set; } = DateTime.Today.AddDays(-30);
        public DateTime ToDate   { get; set; } = DateTime.Today;
        public int    TotalAppointments     { get; set; }
        public int    CompletedAppointments { get; set; }
        public int    CancelledAppointments { get; set; }
        public int    NoShowAppointments    { get; set; }
        public double CompletionRate   => TotalAppointments > 0 ? Math.Round((double)CompletedAppointments / TotalAppointments * 100, 1) : 0;
        public double CancellationRate => TotalAppointments > 0 ? Math.Round((double)CancelledAppointments / TotalAppointments * 100, 1) : 0;
        public double AverageWaitMinutes { get; set; }
        public int    NewPatients        { get; set; }
        public int    TotalPatients      { get; set; }
        public List<DailyAppointmentStat>   DailyStats      { get; set; } = new();
        public List<DoctorPerformanceStat>  DoctorStats     { get; set; } = new();
        public List<StatusBreakdownStat>    StatusBreakdown { get; set; } = new();
        public List<HourlyDistributionStat> HourlyDist      { get; set; } = new();
        public List<SpecializationStat>     SpecStats       { get; set; } = new();
    }

    public class DailyAppointmentStat
    {
        public string Date { get; set; } = string.Empty;
        public int Total { get; set; }
        public int Completed { get; set; }
        public int Cancelled { get; set; }
    }

    public class DoctorPerformanceStat
    {
        public string DoctorName     { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public int    Total          { get; set; }
        public int    Completed      { get; set; }
        public int    Cancelled      { get; set; }
        public double CompletionRate => Total > 0 ? Math.Round((double)Completed / Total * 100, 1) : 0;
        public double AvgWaitMinutes { get; set; }
    }

    public class StatusBreakdownStat
    {
        public string Status { get; set; } = string.Empty;
        public int    Count  { get; set; }
        public string Color  { get; set; } = string.Empty;
    }

    public class HourlyDistributionStat
    {
        public string Hour  { get; set; } = string.Empty;
        public int    Count { get; set; }
    }

    public class SpecializationStat
    {
        public string Specialization { get; set; } = string.Empty;
        public int    Count          { get; set; }
    }
