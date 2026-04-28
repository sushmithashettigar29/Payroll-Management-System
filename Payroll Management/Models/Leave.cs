using System;

namespace Payroll_Management.Models
{
    public class Leave
    {
        public int LeaveId { get; set; }

        public int EmployeeId { get; set; }

        public string EmployeeName { get; set; }

        public string LeaveType { get; set; }

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }

        public string Subject { get; set; }

        public string Reason { get; set; }

        public string Status { get; set; }

        public DateTime AppliedDate { get; set; }
    }
}