using ExcelDataReader;
using Payroll_Management.Helpers;
using Payroll_Management.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.EnterpriseServices.Internal;
using System.Web;
using System.Web.Mvc;


public class HRController : Controller
{
    public HRController()
    {
        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();
            // ================= NOTIFICATION COUNT =================
            string notifQuery = @"SELECT COUNT(*) FROM Notifications WHERE IsRead=0 AND Role='HR'";

            SqlCommand notifCmd = new SqlCommand(notifQuery, conn);
            ViewBag.NotificationCount = (int)notifCmd.ExecuteScalar();
            conn.Close();
        }
    }
    public ActionResult Dashboard()
    {
        if (Session["Role"] == null || Session["Role"].ToString() != "HR")
        {
            return RedirectToAction("Login", "Account");
        }

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            // ================= TOTAL EMPLOYEES =================
            string empQuery = "SELECT COUNT(*) FROM Employees WHERE IsActive=1";
            SqlCommand empCmd = new SqlCommand(empQuery, conn);
            ViewBag.TotalEmployees = (int)empCmd.ExecuteScalar();

            // ================= PENDING LEAVES =================
            string leaveQuery = "SELECT COUNT(*) FROM Leaves WHERE Status='Pending'";
            SqlCommand leaveCmd = new SqlCommand(leaveQuery, conn);
            ViewBag.PendingLeaves = (int)leaveCmd.ExecuteScalar();

            // ================= TODAY LOGINS =================
            string loginQuery = @"SELECT COUNT(*) FROM Attendance 
                             WHERE LoginDate = CAST(GETDATE() AS DATE)";
            SqlCommand loginCmd = new SqlCommand(loginQuery, conn);
            ViewBag.TodayLogins = (int)loginCmd.ExecuteScalar();

            // ================= PAYROLL STATUS =================
            int month = DateTime.Now.Month;
            int year = DateTime.Now.Year;

            string payrollQuery = @"SELECT COUNT(*) FROM Salary 
                       WHERE Month=@m AND Year=@y";

            SqlCommand payrollCmd = new SqlCommand(payrollQuery, conn);
            payrollCmd.Parameters.AddWithValue("@m", month);
            payrollCmd.Parameters.AddWithValue("@y", year);

            int payrollCount = (int)payrollCmd.ExecuteScalar();

            ViewBag.PayrollStatus = payrollCount > 0 ? "Generated" : "Pending";
            ViewBag.MonthYear = DateTime.Now.ToString("MMMM yyyy");


            // ================= PENDING LEAVE LIST =================
            List<Leave> pendingLeaves = new List<Leave>();

            string pendingQuery = @"SELECT TOP 5 L.LeaveId, E.FullName, L.LeaveType, 
                               L.FromDate, L.ToDate
                               FROM Leaves L
                               JOIN Employees E ON L.EmployeeId = E.EmployeeId
                               WHERE L.Status='Pending'
                               ORDER BY L.FromDate DESC";

            SqlCommand pendingCmd = new SqlCommand(pendingQuery, conn);
            SqlDataReader reader = pendingCmd.ExecuteReader();

            while (reader.Read())
            {
                Leave leave = new Leave();

                leave.LeaveId = (int)reader["LeaveId"];
                leave.EmployeeName = reader["FullName"].ToString();
                leave.LeaveType = reader["LeaveType"].ToString();
                leave.FromDate = (DateTime)reader["FromDate"];
                leave.ToDate = (DateTime)reader["ToDate"];

                pendingLeaves.Add(leave);
            }

            reader.Close();

            ViewBag.PendingLeaveList = pendingLeaves;


            // ================= HR RECENT NOTIFICATIONS (WITH NAME) =================
            List<string> hrNotifications = new List<string>();

            string notifQuerys = @"
                SELECT TOP 5 E.FullName, N.Message
                FROM Notifications N
                INNER JOIN Employees E ON N.EmployeeId = E.EmployeeId
                ORDER BY N.CreatedDate DESC";

            SqlCommand notifCmds = new SqlCommand(notifQuerys, conn);

            SqlDataReader readers = notifCmds.ExecuteReader();

            while (readers.Read())   // ✅ FIXED HERE
            {
                string name = readers["FullName"].ToString();
                string message = readers["Message"].ToString();

                hrNotifications.Add(name + " - " + message);
            }

            readers.Close();

            ViewBag.HRNotifications = hrNotifications;

            // ================= UPCOMING PUBLIC HOLIDAYS =================
            List < Holiday > holidays = new List<Holiday>();

            string holidayQuery = @"
                    SELECT HolidayDate, HolidayName
                    FROM PublicHolidays
                    WHERE HolidayDate >= CAST(GETDATE() AS DATE)
                    ORDER BY HolidayDate ASC";

            SqlCommand holidayCmd = new SqlCommand(holidayQuery, conn);

            SqlDataReader holidayReader = holidayCmd.ExecuteReader();

            while (holidayReader.Read())
            {
                Holiday h = new Holiday();

                h.HolidayDate = (DateTime)holidayReader["HolidayDate"];
                h.HolidayName = holidayReader["HolidayName"].ToString();

                holidays.Add(h);
            }

            holidayReader.Close();

            ViewBag.PublicHolidays = holidays;
        }

        return View();
    }
    public ActionResult AddEmployee()
    {
        if (Session["Role"] == null || Session["Role"].ToString() != "HR")
        {
            return RedirectToAction("Login", "Account");
        }

        return View();
    }
    [HttpPost]
    public ActionResult AddEmployee(Employee emp)
    {
        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"
INSERT INTO Employees
(
    Salutation, FirstName, MiddleName, LastName, FullName,
    FatherName, MotherName,
    Email, PersonalPhone, ResidencePhone, EmergencyContact,
    CurrentAddress, PermanentAddress,
    DOB, Age, MaritalStatus, BloodGroup,
    SpouseName, SpouseDOB, MarriageDate,
    ChildrenDetails, ChildrenDOB,
    Department, Designation, DOJ, DOL, IsActive,
    BasicSalary, Allowances, PF, TDS,
    BankName, BankBranch, AccountNumber, IFSCCode,
    PAN, UANNumber
)
VALUES
(
    @Salutation, @FirstName, @MiddleName, @LastName, @FullName,
    @FatherName, @MotherName,
    @Email, @PersonalPhone, @ResidencePhone, @EmergencyContact,
    @CurrentAddress, @PermanentAddress,
    @DOB, @Age, @MaritalStatus, @BloodGroup,
    @SpouseName, @SpouseDOB, @MarriageDate,
    @ChildrenDetails, @ChildrenDOB,
    @Department, @Designation, @DOJ, @DOL, @IsActive,
    @BasicSalary, @Allowances, @PF, @TDS,
    @BankName, @BankBranch, @AccountNumber, @IFSCCode,
    @PAN, @UANNumber
);

SELECT SCOPE_IDENTITY();
";

            SqlCommand cmd = new SqlCommand(query, conn);

            // pass full object directly
            cmd.Parameters.AddWithValue("@Salutation", (object)emp.Salutation ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@FirstName", (object)emp.FirstName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MiddleName", (object)emp.MiddleName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@LastName", (object)emp.LastName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@FullName", (object)emp.FullName ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@FatherName", (object)emp.FatherName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MotherName", (object)emp.MotherName ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@Email", (object)emp.Email ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PersonalPhone", (object)emp.PersonalPhone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ResidencePhone", (object)emp.ResidencePhone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@EmergencyContact", (object)emp.EmergencyContact ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@CurrentAddress", (object)emp.CurrentAddress ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PermanentAddress", (object)emp.PermanentAddress ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@DOB", (object)emp.DOB ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Age", emp.Age);
            cmd.Parameters.AddWithValue("@MaritalStatus", (object)emp.MaritalStatus ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@BloodGroup", (object)emp.BloodGroup ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@SpouseName", (object)emp.SpouseName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@SpouseDOB", (object)emp.SpouseDOB ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MarriageDate", (object)emp.MarriageDate ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@ChildrenDetails", (object)emp.ChildrenDetails ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ChildrenDOB", (object)emp.ChildrenDOB ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@Department", (object)emp.Department ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Designation", (object)emp.Designation ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DOJ", (object)emp.DOJ ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DOL", (object)emp.DOL ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@IsActive", emp.IsActive);

            cmd.Parameters.AddWithValue("@BasicSalary", emp.BasicSalary);
            cmd.Parameters.AddWithValue("@Allowances", emp.Allowances);
            cmd.Parameters.AddWithValue("@PF", emp.PF);
            cmd.Parameters.AddWithValue("@TDS", emp.TDS);

            cmd.Parameters.AddWithValue("@BankName", (object)emp.BankName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@BankBranch", (object)emp.BankBranch ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@AccountNumber", (object)emp.AccountNumber ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@IFSCCode", (object)emp.IFSCCode ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@PAN", (object)emp.PAN ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@UANNumber", (object)emp.UANNumber ?? DBNull.Value);

            int newEmpId = Convert.ToInt32(cmd.ExecuteScalar());

            // ================= CREATE USER =================
            string password = (emp.FirstName ?? "user").ToLower() + "123";

            string userQuery = @"INSERT INTO Users (EmployeeId, Password, Role)
                             VALUES (@empId, @pass, 'Employee')";

            SqlCommand userCmd = new SqlCommand(userQuery, conn);
            userCmd.Parameters.AddWithValue("@empId", newEmpId);
            userCmd.Parameters.AddWithValue("@pass", password);

            userCmd.ExecuteNonQuery();
        }

        ViewBag.Message = "Employee added successfully (Login created)";

        return View();
    }

    [HttpPost]
    public ActionResult EmployeeUploadExcel(HttpPostedFileBase file)
    {
        if (file == null || file.ContentLength == 0)
        {
            ViewBag.Message = "Please upload a valid Excel file.";
            return View("AddEmployee");
        }

        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            using (var stream = file.InputStream)
            using (var reader = ExcelReaderFactory.CreateReader(stream))
            {
                var result = reader.AsDataSet();
                var table = result.Tables[0];

                for (int i = 1; i < table.Rows.Count; i++) // skip header
                {
                    DataRow row = table.Rows[i];

                    // 🔥 SAFE parsing helpers
                    DateTime? ParseDate(object val)
                    {
                        DateTime dt;
                        return DateTime.TryParse(val?.ToString(), out dt) ? dt : (DateTime?)null;
                    }

                    decimal ParseDecimal(object val)
                    {
                        decimal d;
                        return decimal.TryParse(val?.ToString(), out d) ? d : 0;
                    }

                    int ParseInt(object val)
                    {
                        int x;
                        return int.TryParse(val?.ToString(), out x) ? x : 0;
                    }

                    bool ParseBool(object val)
                    {
                        return val != null && (val.ToString() == "1" || val.ToString().ToLower() == "true");
                    }

                    string query = @"INSERT INTO Employees
                    (
                        Salutation, FirstName, MiddleName, LastName, FullName,
                        FatherName, MotherName,
                        Email, PersonalPhone, ResidencePhone, EmergencyContact,
                        CurrentAddress, PermanentAddress,
                        DOB, Age, MaritalStatus, BloodGroup,
                        SpouseName, SpouseDOB, MarriageDate,
                        ChildrenDetails, ChildrenDOB,
                        Department, Designation, DOJ, DOL, IsActive,
                        BasicSalary, Allowances, PF, TDS,
                        BankName, BankBranch, AccountNumber, IFSCCode,
                        PAN, UANNumber
                    )
                    VALUES
                    (
                        @Salutation, @FirstName, @MiddleName, @LastName, @FullName,
                        @FatherName, @MotherName,
                        @Email, @PersonalPhone, @ResidencePhone, @EmergencyContact,
                        @CurrentAddress, @PermanentAddress,
                        @DOB, @Age, @MaritalStatus, @BloodGroup,
                        @SpouseName, @SpouseDOB, @MarriageDate,
                        @ChildrenDetails, @ChildrenDOB,
                        @Department, @Designation, @DOJ, @DOL, @IsActive,
                        @BasicSalary, @Allowances, @PF, @TDS,
                        @BankName, @BankBranch, @AccountNumber, @IFSCCode,
                        @PAN, @UANNumber
                    );

                    SELECT SCOPE_IDENTITY();";

                    SqlCommand cmd = new SqlCommand(query, conn);

                    // Map columns (index-based)
                    cmd.Parameters.AddWithValue("@Salutation", row[0] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@FirstName", row[1] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MiddleName", row[2] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@LastName", row[3] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@FullName", row[4] ?? DBNull.Value);

                    cmd.Parameters.AddWithValue("@FatherName", row[5] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MotherName", row[6] ?? DBNull.Value);

                    cmd.Parameters.AddWithValue("@Email", row[7] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@PersonalPhone", row[8] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ResidencePhone", row[9] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@EmergencyContact", row[10] ?? DBNull.Value);

                    cmd.Parameters.AddWithValue("@CurrentAddress", row[11] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@PermanentAddress", row[12] ?? DBNull.Value);

                    cmd.Parameters.AddWithValue("@DOB", (object)ParseDate(row[13]) ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Age", ParseInt(row[14]));
                    cmd.Parameters.AddWithValue("@MaritalStatus", row[15] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@BloodGroup", row[16] ?? DBNull.Value);

                    cmd.Parameters.AddWithValue("@SpouseName", row[17] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@SpouseDOB", (object)ParseDate(row[18]) ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MarriageDate", (object)ParseDate(row[19]) ?? DBNull.Value);

                    cmd.Parameters.AddWithValue("@ChildrenDetails", row[20] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ChildrenDOB", row[21] ?? DBNull.Value);

                    cmd.Parameters.AddWithValue("@Department", row[22] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Designation", row[23] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@DOJ", (object)ParseDate(row[24]) ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@DOL", (object)ParseDate(row[25]) ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@IsActive", ParseBool(row[26]));

                    cmd.Parameters.AddWithValue("@BasicSalary", ParseDecimal(row[27]));
                    cmd.Parameters.AddWithValue("@Allowances", ParseDecimal(row[28]));
                    cmd.Parameters.AddWithValue("@PF", ParseDecimal(row[29]));
                    cmd.Parameters.AddWithValue("@TDS", ParseDecimal(row[30]));

                    cmd.Parameters.AddWithValue("@BankName", row[31] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@BankBranch", row[32] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@AccountNumber", row[33] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@IFSCCode", row[34] ?? DBNull.Value);

                    cmd.Parameters.AddWithValue("@PAN", row[35] ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@UANNumber", row[36] ?? DBNull.Value);

                    int newEmpId = Convert.ToInt32(cmd.ExecuteScalar());

                    // 🔥 Create User
                    string password = (row[1]?.ToString() ?? "user").ToLower() + "123";

                    string userQuery = @"INSERT INTO Users (EmployeeId, Password, Role)
                                     VALUES (@empId, @pass, 'Employee')";

                    SqlCommand userCmd = new SqlCommand(userQuery, conn);
                    userCmd.Parameters.AddWithValue("@empId", newEmpId);
                    userCmd.Parameters.AddWithValue("@pass", password);
                    userCmd.ExecuteNonQuery();
                }
            }
        }

        ViewBag.Message = "Bulk employee upload successful!";
        return View("EmployeeList");
    }
    public ActionResult EmployeeList()
    {
        List<Employee> employees = new List<Employee>();

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = "SELECT EmployeeId, FullName, Designation, Department, BasicSalary, IsActive FROM Employees";

            SqlCommand cmd = new SqlCommand(query, conn);
            SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                Employee emp = new Employee();

                // EmployeeId (safe)
                int empId;
                int.TryParse(reader["EmployeeId"]?.ToString(), out empId);
                emp.EmployeeId = empId;

                // Strings
                emp.FullName = reader["FullName"]?.ToString() ?? "";
                emp.Designation = reader["Designation"]?.ToString() ?? "";
                emp.Department = reader["Department"]?.ToString() ?? "";
                // Salary (100% safe)
                decimal salary;
                decimal.TryParse(reader["BasicSalary"]?.ToString(), out salary);
                emp.BasicSalary = salary;

                // Bool (safe)
                bool isActive;
                bool.TryParse(reader["IsActive"]?.ToString(), out isActive);
                emp.IsActive = isActive;

                employees.Add(emp);
            }
        }

        return View(employees);
    }

    public ActionResult LeaveApproval()
    {
        List<Leave> leaves = new List<Leave>();

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"SELECT L.LeaveId, E.EmployeeId, L.LeaveType,
                         L.FromDate, L.ToDate, L.Subject, L.Reason, L.Status
                         FROM Leaves L
                         JOIN Employees E ON L.EmployeeId = E.EmployeeId";

            SqlCommand cmd = new SqlCommand(query, conn);

            SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                Leave leave = new Leave();

                leave.LeaveId = (int)reader["LeaveId"];
                leave.EmployeeId = (int)reader["EmployeeId"];
                leave.LeaveType = reader["LeaveType"].ToString();
                leave.FromDate = (DateTime)reader["FromDate"];
                leave.ToDate = (DateTime)reader["ToDate"];
                leave.Subject = reader["Subject"].ToString();
                leave.Reason = reader["Reason"].ToString();
                leave.Status = reader["Status"].ToString();

                leaves.Add(leave);
            }
        }

        return View(leaves);
    }

    public ActionResult AddPublicHolidays()
    {
        return View();
    }

    

    [HttpPost]
    public ActionResult AddPublicHolidays(HttpPostedFileBase file)
    {
        if (file == null || file.ContentLength == 0)
        {
            ViewBag.Message = "Please upload a valid Excel file.";
            return View();
        }

        var holidays = new List<Holiday>();

        // Required for ExcelDataReader (for older .NET)
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

        using (var stream = file.InputStream)
        using (var reader = ExcelReaderFactory.CreateReader(stream))
        {
            var result = reader.AsDataSet();
            DataTable table = result.Tables[0]; // First sheet

            for (int i = 1; i < table.Rows.Count; i++) // Skip header
            {
                DateTime holidayDate;
                string holidayName = table.Rows[i][1]?.ToString();

                if (DateTime.TryParse(table.Rows[i][0]?.ToString(), out holidayDate))
                {
                    holidays.Add(new Holiday
                    {
                        HolidayDate = holidayDate,
                        HolidayName = holidayName
                    });
                }
            }
        }
        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            foreach (var holiday in holidays)
            {
                string checkQuery = @"SELECT COUNT(*) FROM PublicHolidays WHERE HolidayDate = @Date";

                using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                {
                    checkCmd.Parameters.Add("@Date", SqlDbType.Date).Value = holiday.HolidayDate;

                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists == 0)
                    {
                        string insertQuery = @"INSERT INTO PublicHolidays (HolidayDate, HolidayName)
                                               VALUES (@Date, @Name)";

                        using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                        {
                            cmd.Parameters.Add("@Date", SqlDbType.Date).Value = holiday.HolidayDate;
                            cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = holiday.HolidayName;

                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        ViewBag.Message = "Public holidays uploaded successfully!";
        return View();
    }


    [HttpPost]
    public ActionResult ApproveLeave(int id)
    {
        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            // 1️⃣ UPDATE STATUS
            string updateQuery = "UPDATE Leaves SET Status='Approved' WHERE LeaveId=@id";
            SqlCommand cmd = new SqlCommand(updateQuery, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();

            // 2️⃣ GET EmployeeId
            string getEmpQuery = "SELECT EmployeeId FROM Leaves WHERE LeaveId=@id";
            SqlCommand getEmpCmd = new SqlCommand(getEmpQuery, conn);
            getEmpCmd.Parameters.AddWithValue("@id", id);

            int empId = Convert.ToInt32(getEmpCmd.ExecuteScalar());

            // 3️⃣ INSERT NOTIFICATION (FOR EMPLOYEE)
            string notifyQuery = @"
INSERT INTO Notifications (EmployeeId, Message, IsRead, CreatedDate, Role)
VALUES (@empId, 'Your leave has been approved', 0, GETDATE(), 'Employee')";

            SqlCommand notifyCmd = new SqlCommand(notifyQuery, conn);
            notifyCmd.Parameters.AddWithValue("@empId", empId);
            notifyCmd.ExecuteNonQuery();
        }

        return RedirectToAction("LeaveApproval");
    }

    [HttpPost]
    public ActionResult RejectLeave(int id)
    {
        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            // 1️⃣ UPDATE STATUS
            string updateQuery = "UPDATE Leaves SET Status='Rejected' WHERE LeaveId=@id";
            SqlCommand cmd = new SqlCommand(updateQuery, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();

            // 2️⃣ GET EmployeeId
            string getEmpQuery = "SELECT EmployeeId FROM Leaves WHERE LeaveId=@id";
            SqlCommand getEmpCmd = new SqlCommand(getEmpQuery, conn);
            getEmpCmd.Parameters.AddWithValue("@id", id);

            int empId = Convert.ToInt32(getEmpCmd.ExecuteScalar());

            // 3️⃣ INSERT NOTIFICATION
            string notifyQuery = @"
INSERT INTO Notifications (EmployeeId, Message, IsRead, CreatedDate, Role)
VALUES (@empId, 'Your leave has been rejected', 0, GETDATE(), 'Employee')";

            SqlCommand notifyCmd = new SqlCommand(notifyQuery, conn);
            notifyCmd.Parameters.AddWithValue("@empId", empId);
            notifyCmd.ExecuteNonQuery();
        }

        return RedirectToAction("LeaveApproval");
    }

    public ActionResult GetNotifications()
    {
        if (Session["Role"] == null || Session["Role"].ToString() != "HR")
        {
            return RedirectToAction("Login", "Account");
        }

        List<Notification> list = new List<Notification>();

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"SELECT TOP 5 NotificationId, EmployeeId, Message, CreatedDate
FROM Notifications
WHERE Role='HR' AND IsRead = 0
ORDER BY CreatedDate DESC";

            SqlCommand cmd = new SqlCommand(query, conn);

            SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                Notification n = new Notification();

                n.NotificationId = Convert.ToInt32(reader["NotificationId"]);
                n.EmployeeId = Convert.ToInt32(reader["EmployeeId"]);
                n.Message = reader["Message"].ToString();
                n.CreatedDate = Convert.ToDateTime(reader["CreatedDate"]);

                list.Add(n);
            }

            reader.Close();
        }

        return PartialView("_Notifications", list);
    }

    public ActionResult Attendence()
    {
        if (Session["Role"] == null || Session["Role"].ToString() != "HR")
        {
            return RedirectToAction("Login", "Account");
        }

        List<Attendance> attendanceList = new List<Attendance>();

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"
        SELECT A.AttendanceId, A.EmployeeId, E.FullName, E.Department,
               A.LoginDate, A.LoginTime
        FROM Attendance A
        INNER JOIN Employees E ON A.EmployeeId = E.EmployeeId
        ORDER BY A.LoginDate DESC, A.LoginTime DESC";

            SqlCommand cmd = new SqlCommand(query, conn);

            SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                Attendance att = new Attendance();

                att.AttendanceId = Convert.ToInt32(reader["AttendanceId"]);
                att.EmployeeId = Convert.ToInt32(reader["EmployeeId"]);

                att.LoginDate = Convert.ToDateTime(reader["LoginDate"]);
                TimeSpan time = (TimeSpan)reader["LoginTime"];
                att.LoginTime = DateTime.Today.Add(time);

                att.FullName = reader["FullName"].ToString();
                att.Department = reader["Department"].ToString();

                attendanceList.Add(att);
            }
        }

        return View(attendanceList);
    }

    private DateTime? ParseDate(object value)
    {
        DateTime date;
        if (DateTime.TryParse(value?.ToString(), out date))
            return date;

        return null;
    }

    [HttpPost]
    public ActionResult UploadExcel(HttpPostedFileBase file)
    {
        if (file != null && file.ContentLength > 0)
        {
            //System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

            using (var stream = file.InputStream)
            {
                using (var reader = ExcelDataReader.ExcelReaderFactory.CreateReader(stream))
                {
                    var result = reader.AsDataSet();
                    var table = result.Tables[0];

                    using (SqlConnection conn = DbHelper.GetConnection())
                    {
                        conn.Open();

                        for (int i = 1; i < table.Rows.Count; i++)
                        {
                            var row = table.Rows[i];

                            string query = @"INSERT INTO Employees VALUES (
                        @SlNo,@Salutation,@FirstName,@MiddleName,@LastName,@FullName,
                        @Father,@Mother,@CurrAddr,@PermAddr,@Marital,@Spouse,@SpouseDOB,@Marriage,
                        @Children,@ChildrenDOB,@Email,@Phone,@ResPhone,@Emergency,
                        @PAN,@Passport,@Vehicle,@Blood,
                        @Bank,@Branch,@IFSC,@Account,@AccType,@AccName,
                        @EmpCode,@DOB,@DOJ,@DesJoin,@DOL,@Age,
                        @Monthly,@GrossWords,@Current,@Annual,@AnnualWords,
                        @Designation,@ESI,@PF,@UAN,@Bank2,1)";

                            SqlCommand cmd = new SqlCommand(query, conn);

                            cmd.Parameters.AddWithValue("@SlNo", row[0]);
                            cmd.Parameters.AddWithValue("@Salutation", row[1]);
                            cmd.Parameters.AddWithValue("@FirstName", row[2]);
                            cmd.Parameters.AddWithValue("@MiddleName", row[3]);
                            cmd.Parameters.AddWithValue("@LastName", row[4]);
                            cmd.Parameters.AddWithValue("@FullName", row[5]);

                            cmd.Parameters.AddWithValue("@Father", row[6]);
                            cmd.Parameters.AddWithValue("@Mother", row[7]);

                            cmd.Parameters.AddWithValue("@CurrAddr", row[8]);
                            cmd.Parameters.AddWithValue("@PermAddr", row[9]);

                            cmd.Parameters.AddWithValue("@Marital", row[10]);
                            cmd.Parameters.AddWithValue("@Spouse", row[11]);
                            cmd.Parameters.AddWithValue("@SpouseDOB", (object)ParseDate(row[12]) ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@Marriage", (object)ParseDate(row[13]) ?? DBNull.Value);

                            cmd.Parameters.AddWithValue("@Children", row[14]);
                            cmd.Parameters.AddWithValue("@ChildrenDOB", row[15]);

                            cmd.Parameters.AddWithValue("@Email", row[16]);
                            cmd.Parameters.AddWithValue("@Phone", row[17]);
                            cmd.Parameters.AddWithValue("@ResPhone", row[18]);
                            cmd.Parameters.AddWithValue("@Emergency", row[19]);

                            cmd.Parameters.AddWithValue("@PAN", row[20]);
                            cmd.Parameters.AddWithValue("@Passport", row[21]);
                            cmd.Parameters.AddWithValue("@Vehicle", row[22]);
                            cmd.Parameters.AddWithValue("@Blood", row[23]);

                            cmd.Parameters.AddWithValue("@Bank", row[24]);
                            cmd.Parameters.AddWithValue("@Branch", row[25]);
                            cmd.Parameters.AddWithValue("@IFSC", row[26]);
                            cmd.Parameters.AddWithValue("@Account", row[27]);
                            cmd.Parameters.AddWithValue("@AccType", row[28]);
                            cmd.Parameters.AddWithValue("@AccName", row[29]);

                            cmd.Parameters.AddWithValue("@EmpCode", row[30]);
                            cmd.Parameters.AddWithValue("@DOB", (object)ParseDate(row[31]) ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@DOJ", (object)ParseDate(row[32]) ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@DesJoin", row[33]);
                            cmd.Parameters.AddWithValue("@DOL", (object)ParseDate(row[34]) ?? DBNull.Value);

                            cmd.Parameters.AddWithValue("@Age", row[35]);

                            cmd.Parameters.AddWithValue("@Monthly", row[36]);
                            cmd.Parameters.AddWithValue("@GrossWords", row[37]);
                            cmd.Parameters.AddWithValue("@Current", row[38]);
                            cmd.Parameters.AddWithValue("@Annual", row[39]);
                            cmd.Parameters.AddWithValue("@AnnualWords", row[40]);

                            cmd.Parameters.AddWithValue("@Designation", row[41]);

                            cmd.Parameters.AddWithValue("@ESI", row[42]);
                            cmd.Parameters.AddWithValue("@PF", row[43]);
                            cmd.Parameters.AddWithValue("@UAN", row[44]);

                            cmd.Parameters.AddWithValue("@Bank2", row[45]);

                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        return RedirectToAction("EmployeeList");
    }


    [HttpPost]
    public ActionResult MarkAsRead(int id)
    {
        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"UPDATE Notifications 
                         SET IsRead = 1 
                         WHERE NotificationId = @id AND Role='HR'";

            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        return new HttpStatusCodeResult(200);
    }

    [HttpPost]
    public ActionResult MarkAllAsRead()
    {
        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"UPDATE Notifications 
                         SET IsRead = 1 
                         WHERE Role='HR' AND IsRead = 0";

            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.ExecuteNonQuery();
        }

        return new HttpStatusCodeResult(200);
    }


    public JsonResult GetEmployee(int id)
    {
        Employee emp = new Employee();

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = "SELECT * FROM Employees WHERE EmployeeId=@id";
            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", id);

            SqlDataReader reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                emp.EmployeeId = (int)reader["EmployeeId"];
                emp.FullName = reader["FullName"].ToString();
                emp.Email = reader["Email"].ToString();
                emp.Department = reader["Department"].ToString();
                emp.Designation = reader["Designation"].ToString();
                emp.BasicSalary = Convert.ToDecimal(reader["BasicSalary"]);
                emp.IsActive = (bool)reader["IsActive"];
            }
        }

        return Json(emp, JsonRequestBehavior.AllowGet);
    }

    [HttpPost]
    public JsonResult UpdateEmployee(Employee emp)
    {
        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"UPDATE Employees SET
                        FullName=@FullName,
                        Email=@Email,
                        Department=@Department,
                        Designation=@Designation,
                        BasicSalary=@BasicSalary,
                        IsActive=@IsActive
                        WHERE EmployeeId=@Id";

            SqlCommand cmd = new SqlCommand(query, conn);

            cmd.Parameters.AddWithValue("@FullName", emp.FullName);
            cmd.Parameters.AddWithValue("@Email", emp.Email);
            cmd.Parameters.AddWithValue("@Department", emp.Department);
            cmd.Parameters.AddWithValue("@Designation", emp.Designation);
            cmd.Parameters.AddWithValue("@BasicSalary", emp.BasicSalary);
            cmd.Parameters.AddWithValue("@IsActive", emp.IsActive);
            cmd.Parameters.AddWithValue("@Id", emp.EmployeeId);

            cmd.ExecuteNonQuery();
        }

        return Json(new { success = true });
    }
}