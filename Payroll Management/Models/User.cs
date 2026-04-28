namespace Payroll_Management.Models
{
    public class User
    {
        public int UserId { get; set; }

        public int EmployeeId { get; set; }

        public string Password { get; set; }

        public string Role { get; set; }
    }
}