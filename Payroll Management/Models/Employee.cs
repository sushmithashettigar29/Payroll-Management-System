using System;

namespace Payroll_Management.Models
{
    public class Employee
    {
        // ===== PRIMARY =====
        public int EmployeeId { get; set; }

        // ===== NAME =====
        public string Salutation { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string FullName { get; set; }

        // ===== FAMILY =====
        public string FatherName { get; set; }
        public string MotherName { get; set; }

        // ===== CONTACT =====
        public string Email { get; set; }
        public string PersonalPhone { get; set; }
        public string ResidencePhone { get; set; }
        public string EmergencyContact { get; set; }

        // ===== ADDRESS =====
        public string CurrentAddress { get; set; }
        public string PermanentAddress { get; set; }

        // ===== PERSONAL =====
        public DateTime? DOB { get; set; }
        public int Age { get; set; }
        public string MaritalStatus { get; set; }
        public string BloodGroup { get; set; }

        // ===== SPOUSE =====
        public string SpouseName { get; set; }
        public DateTime? SpouseDOB { get; set; }
        public DateTime? MarriageDate { get; set; }

        // ===== CHILDREN =====
        public string ChildrenDetails { get; set; }
        public string ChildrenDOB { get; set; }

        // ===== JOB =====
        public string Department { get; set; }
        public string Designation { get; set; }
        public DateTime? DOJ { get; set; }
        public DateTime? DOL { get; set; }
        public bool IsActive { get; set; }

        // ===== SALARY =====
        public decimal BasicSalary { get; set; }
        public decimal Allowances { get; set; }
        public decimal PF { get; set; }
        public decimal TDS { get; set; }

        // ===== BANK =====
        public string BankName { get; set; }
        public string BankBranch { get; set; }
        public string AccountNumber { get; set; }
        public string IFSCCode { get; set; }

        // ===== IDs =====
        public string PAN { get; set; }
        public string UANNumber { get; set; }
    }
}