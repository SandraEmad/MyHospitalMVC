using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MyHospitalMVC.Models
{
    public class DoctorPanelViewModel
    {
        public Doctor Doctor { get; set; }

        public List<Appointment> TodayAppointments { get; set; }

        public List<Appointment> ActiveBookings { get; set; }

        public int ActiveCount { get; set; }
        public int InConsultCount { get; set; }
        public int PrescriptionsToday { get; set; }
        public int CompletedToday { get; set; }

        public DoctorSchedule Schedule { get; set; }
    }
}