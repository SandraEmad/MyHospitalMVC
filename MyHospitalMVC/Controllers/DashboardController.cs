using Microsoft.AspNet.Identity;
using MyHospitalMVC.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Data.Entity;

namespace MyHospitalMVC.Controllers
{
    [Authorize(Roles=RoleName.Admin)]
    public class DashboardController : BaseController
    {
        // GET: Dashboard
     
        public ActionResult Index()
        {
            DateTime today = DateTime.Today;
            DateTime tomorrow = today.AddDays(1);

            var vm = new DashboardStatsViewModel
            {
             
                DoctorsCount = db.Doctors.Count(d => !d.IsDeleted),
                PatientsCount = db.Patients.Count(p => !p.IsDeleted),
                SpecializationsCount = db.Specializations.Count(),
                TotalAppointmentsCount = db.Appointments.Count(),
                PrescriptionsCount = db.Prescriptions.Count(),
                TodayAppointmentsCount = db.Appointments
                    .Count(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow),

                LatestPrescriptions = db.Prescriptions
                    .OrderByDescending(p => p.Date)
                    .Take(5)
                    .Select(p => new LatestPrescriptionVM
                    {
                        PatientName = p.Patient.Name,
                        DoctorName = p.Doctor.Name,
                        Date = p.Date,
                        Diagnosis = p.Diagnosis
                    })
                    .ToList(),

                TopDoctors = db.Prescriptions
                    .GroupBy(p => new { p.DoctorId, DoctorName = p.Doctor.Name, SpecName = p.Doctor.Specialization.Name })
                    .Select(g => new TopDoctorVM
                    {
                        Name = g.Key.DoctorName,
                        Specialization = g.Key.SpecName,
                        PrescriptionsCount = g.Count()
                    })
                    .OrderByDescending(x => x.PrescriptionsCount)
                    .Take(5)
                    .ToList()
            };

            return View(vm);
        }


        public ActionResult PatientsPerSpecializationChart()
        {
            var data = db.Specializations
                .Select(s => new
                {
                    s.Name,
                    PatientsCount = s.Patients.Count(p => !p.IsDeleted)
                })
                .OrderByDescending(x => x.PatientsCount)
                .ToList();

            var chart = new Chart(width: 600, height: 400)
                .AddTitle("Patients per Specialization")
                .AddSeries(
                    name: "Patients",
                    chartType: "Column",
                      xValue: data.Select(x => x.Name).ToList(),
             yValues: data.Select(x => x.PatientsCount).ToList());

            return File(chart.GetBytes("png"), "image/png");
        }

        public ActionResult DoctorsPerSpecializationChart()
        {
            var data = db.Specializations
                .Select(s => new
                {
                    s.Name,
                    DoctorsCount = s.Doctors.Count(d => !d.IsDeleted)
                })
                .ToList()
                .Where(x => x.DoctorsCount > 0) 
                .ToList();

            var chart = new Chart(width: 600, height: 400)
                .AddTitle("Doctors per Specialization")
                .AddLegend("Specializations")
                .AddSeries(
                    name: "Doctors",
                    chartType: "Pie",
                    xValue: data.Select(x => x.Name).ToList(),
                    yValues: data.Select(x => x.DoctorsCount).ToList());

            return File(chart.GetBytes("png"), "image/png");
        }

        public ActionResult PrescriptionsPerMonthChart()
        {
            var today = DateTime.Today;
            var start = new DateTime(today.Year, today.Month, 1).AddMonths(-11);

            var raw = db.Prescriptions
                .Where(p => p.Date >= start)
                .GroupBy(p => new { p.Date.Year, p.Date.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                .ToList()
                .ToDictionary(x => new DateTime(x.Year, x.Month, 1), x => x.Count);

            var labels = new List<string>();
            var values = new List<int>();
            for (var m = start; m <= today; m = m.AddMonths(1))
            {
                var key = new DateTime(m.Year, m.Month, 1);
                labels.Add(m.ToString("MMM yyyy"));
                values.Add(raw.ContainsKey(key) ? raw[key] : 0);
            }
            var chart = new Chart(width: 600, height: 400)
    .AddTitle("Prescriptions - Last 12 Months")
    .AddSeries(
        name: "Prescriptions",
        chartType: "Line",
        xValue: labels.ToList(),
        yValues: values.ToList());

            return File(chart.GetBytes("png"), "image/png");
          
        }

        public ActionResult AppointmentsStatusChart()
        {

            var data = db.Appointments
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList();

            var chart = new Chart(width: 600, height: 400)
                .AddTitle("Appointments by Status")
                .AddSeries(
                    name: "Appointments",
                    chartType: "Column",
                      xValue: data.Select(x => x.Status.ToString()).ToList(),
            yValues: data.Select(x => x.Count).ToList());

            return File(chart.GetBytes("png"), "image/png");
        }

        public ActionResult AllPatient(int? page, PatientStatus? status)
        {
           
            var query = db.Patients
                .Include(p => p.Specialization)
                .Where(p => !p.IsDeleted);

            if (status.HasValue)
            {
                PatientStatus s = status.Value;
                query = query.Where(p => p.Status == s);
            }

            var list = query.OrderBy(p => p.Id).ToPagedList(page ?? 1, 5);

            ViewBag.Status = status.HasValue ? (int?)status.Value : null;
            return View(list);
        }

        public ActionResult PrescriptionDetail(int PatientId)
        {
            Patient patient = db.Patients.FirstOrDefault(p => p.Id == PatientId && !p.IsDeleted);
            if (patient == null) return HttpNotFound();
            Prescription prescription = db.Prescriptions
                .Include(p => p.Doctor.Specialization)
                .Include(p => p.Patient)
                .Where(p => p.PatientId == PatientId)
                .OrderByDescending(p => p.Date)
               .FirstOrDefault();


            if (prescription == null)
            {
                TempData["Error"] = patient.Name + " has no prescriptions yet.";
                return RedirectToAction("AllPatient");
            }
            return View(prescription);
        }

        public void ExportPatients()
        {
            var data = db.Patients
                         .Include(p => p.Specialization)
                         .Where(p => !p.IsDeleted)
                         .OrderBy(p => p.Id)
                         .ToList()
                         .Select(p => new
                         {
                             Code = p.Code,
                             Name = p.Name,
                             Age = p.Age,
                             Gender = p.GenderValue.ToString(),
                             Specialization = p.Specialization.Name,
                             Phone = p.Phone,
                             Status = p.StatusValue.ToString()
                         })
                         .ToList();

            ExportToExcel(data, "Patients");
        }
    }
}