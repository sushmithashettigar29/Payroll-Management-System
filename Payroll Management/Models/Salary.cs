namespace Payroll_Management.Models
{
    public class Salary
    {
        public int SalaryId { get; set; }

        public int EmployeeId { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }

        public decimal Basic { get; set; }
        public decimal Allowances { get; set; }
        public decimal PF { get; set; }
        public decimal TDS { get; set; }

        public decimal NetSalary { get; set; }
    }
}