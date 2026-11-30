using System;
using System.ComponentModel.DataAnnotations;

namespace MyHospitalMVC.Models
{
    public class SpecializationMetadata
    {
        [Required(ErrorMessage = "Name is required."),
         StringLength(50, MinimumLength = 2, ErrorMessage = "Name must be 2 to 50 characters.")]
        [Display(Name = "Name")]
        public string Name { get; set; }
    }
    public class DoctorMetadata
    {
        [Required, StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2 to 100 characters.")]
        [Display(Name = "Name")]
        public string Name { get; set; }

        [Required, RegularExpression(@"^01\d{9}$", ErrorMessage = "Phone must be 11 digits and start with 01.")]
        [Display(Name = "Phone")]
        public string Phone { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please choose a specialization.")]
        [Display(Name = "Specialization")]
        public int SpecializationId { get; set; }
    }

    public class PatientMetadata
    {
        [Required, StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2 to 100 characters.")]
        [Display(Name = "Name")]
        public string Name { get; set; }

        [Range(0, 120, ErrorMessage = "Age must be between 0 and 120.")]
        [Display(Name = "Age")]
        public int Age { get; set; }

        [Range(1, 2, ErrorMessage = "Please choose a gender.")]
        [Display(Name = "Gender")]
        public byte Gender { get; set; }        

        [Required, RegularExpression(@"^01\d{9}$", ErrorMessage = "Phone must be 11 digits and start with 01.")]
        [Display(Name = "Phone")]
        public string Phone { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please choose a specialization.")]
        [Display(Name = "Specialization")]
        public int SpecializationId { get; set; }
    }

    public class PrescriptionMetadata
    {
        [Required, StringLength(500)]
        [Display(Name = "Diagnosis")]
        public string Diagnosis { get; set; }

        [Required, StringLength(1000)]
        [Display(Name = "Medicines")]
        public string Medicines { get; set; }

        [StringLength(1000)]
        [Display(Name = "Notes")]
        public string Notes { get; set; }
    }
    public class DoctorScheduleMetadata
    {
        [Range(0, 6, ErrorMessage = "Please choose a day.")]
        [Display(Name = "Day")]
        public byte WeekDay { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "From")]
        public TimeSpan StartTime { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "To")]
        public TimeSpan EndTime { get; set; }

        [Range(1, 200, ErrorMessage = "Max patients must be between 1 and 200.")]
        [Display(Name = "Max patients")]
        public int MaxPatients { get; set; }
    }

    public class AppointmentMetadata
    {
        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateTime AppointmentDate { get; set; }

        [StringLength(500, ErrorMessage = "Complaint must be 500 characters or less.")]
        [Display(Name = "Complaint")]
        public string Complaint { get; set; }

        [Display(Name = "Doctor notes")]
        public string DoctorNotes { get; set; }
    }
}