using System;
using System.ComponentModel.DataAnnotations;
using MyHospitalMVC.Models;

namespace MyHospitalMVC.Models
{
    public interface IDisplayable
    {
        string DisplayName { get; }
    }

    [MetadataType(typeof(SpecializationMetadata))]
    public partial class Specialization
    {
    }
    [MetadataType(typeof(DoctorMetadata))]
    public partial class Doctor : IDisplayable
    {
        public string Code => "D-" + Id;
        public string DisplayName => "Dr. " + Name;

        public void MarkAsDeleted() => IsDeleted = true;
    }

    [MetadataType(typeof(PatientMetadata))]
    public partial class Patient : IDisplayable
    {
        public string Code => "P-" + Id;
        public string DisplayName => Name;

        public Gender GenderValue => (Gender)Gender;
        public PatientStatus StatusValue => (PatientStatus)Status;

        public void MarkAsDeleted() => IsDeleted = true;

        public void ChangeStatus(PatientStatus newStatus)
        {
            if (StatusValue == PatientStatus.ExitHospital)
                throw new InvalidOperationException("Patient has already left the hospital.");

            Status = newStatus;
        }
    }

    [MetadataType(typeof(PrescriptionMetadata))]
    public partial class Prescription
    {
        public string Code => "RX-" + Id;
    }
    [MetadataType(typeof(DoctorScheduleMetadata))]
    public partial class DoctorSchedule
    {
        public string WeekDayName => WeekDay.ToString();
    }

    [MetadataType(typeof(AppointmentMetadata))]
    public partial class Appointment
    {
        public string Code => "A-" + Id;

        public bool IsPending => Status == AppointmentStatus.Pending;

        public void ChangeStatus(AppointmentStatus newStatus)
        {
            if (Status != AppointmentStatus.Pending)
                throw new InvalidOperationException("Only pending appointments can be changed.");

            Status = newStatus;
        }
    }

}