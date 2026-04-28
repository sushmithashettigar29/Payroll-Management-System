using System;

namespace Payroll_Management.Models
{
    public class Attendance
    {
        public int AttendanceId { get; set; }
        public int EmployeeId { get; set; }

        public DateTime LoginDate { get; set; }
        public DateTime LoginTime { get; set; }
        public string FullName { get; set; }
        public string Department { get; set; }
    }
}