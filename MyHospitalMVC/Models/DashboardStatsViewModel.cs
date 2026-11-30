using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MyHospitalMVC.Models
{
    public class DashboardStatsViewModel
    {
        public int DoctorsCount { get; set; }
        public int PatientsCount { get; set; }
        public int TodayAppointmentsCount { get; set; }
        public int PrescriptionsCount { get; set; }
        public int TotalAppointmentsCount { get; set; }
        public int SpecializationsCount { get; set; }

        public List<LatestPrescriptionVM> LatestPrescriptions { get; set; }
        public List<TopDoctorVM> TopDoctors { get; set; }
    }
    public class LatestPrescriptionVM
    {
        public string PatientName { get; set; }
        public string DoctorName { get; set; }
        public DateTime Date { get; set; }
        public string Diagnosis { get; set; }
    }

    public class TopDoctorVM
    {
        public string Name { get; set; }
        public string Specialization { get; set; }
        public int PrescriptionsCount { get; set; }
    }
}