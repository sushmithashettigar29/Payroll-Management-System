using Payroll_Management.Helpers;
using Payroll_Management.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Web.Mvc;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.IO;
public class EmployeeController : Controller
{
    protected override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        // 🔒 Session check
        if (Session["EmployeeId"] == null)
        {
            filterContext.Result = RedirectToAction("Login", "Account");
            return;
        }

        int employeeId = Convert.ToInt32(Session["EmployeeId"]);

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string notifQuery = @"SELECT COUNT(*) FROM Notifications 
                                 WHERE EmployeeId=@id 
                                 AND Role='Employee' 
                                 AND IsRead=0";

            SqlCommand notifCmd = new SqlCommand(notifQuery, conn);
            notifCmd.Parameters.AddWithValue("@id", employeeId);

            ViewBag.NotificationCount = (int)notifCmd.ExecuteScalar();
        }

        base.OnActionExecuting(filterContext);
    }
    public ActionResult Dashboard()
    {
        if (Session["EmployeeId"] == null)
            return RedirectToAction("Login", "Account");

        int employeeId = Convert.ToInt32(Session["EmployeeId"]);

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            // ================= AUTO SALARY GENERATION =================

            int currentMonth = DateTime.Now.Month;
            int currentYear = DateTime.Now.Year;
            int today = DateTime.Now.Day;

            if (today >= 28)
            {
                string checkSalaryQuery = @"SELECT COUNT(*) FROM Salary 
                                   WHERE EmployeeId=@id 
                                   AND Month=@month 
                                   AND Year=@year";

                SqlCommand checkCmd = new SqlCommand(checkSalaryQuery, conn);
                checkCmd.Parameters.AddWithValue("@id", employeeId);
                checkCmd.Parameters.AddWithValue("@month", currentMonth);
                checkCmd.Parameters.AddWithValue("@year", currentYear);

                int salaryExists = (int)checkCmd.ExecuteScalar();

                if (salaryExists == 0)
                {
                    string empQuery = @"SELECT BasicSalary, Allowances, PF, TDS 
                                FROM Employees WHERE EmployeeId=@id";

                    SqlCommand empCmd = new SqlCommand(empQuery, conn);
                    empCmd.Parameters.AddWithValue("@id", employeeId);

                    SqlDataReader reader = empCmd.ExecuteReader();

                    decimal basic = 0, allowances = 0, pf = 0, tds = 0;

                    if (reader.Read())
                    {
                        basic = Convert.ToDecimal(reader["BasicSalary"]);
                        allowances = Convert.ToDecimal(reader["Allowances"]);
                        pf = Convert.ToDecimal(reader["PF"]);
                        tds = Convert.ToDecimal(reader["TDS"]);
                    }

                    reader.Close();

                    string salaryPresentQuery = @"SELECT COUNT(*) FROM Attendance
                                             WHERE EmployeeId=@id
                                             AND MONTH(LoginDate)=@month
                                             AND YEAR(LoginDate)=@year";

                    SqlCommand salaryPresentCmd = new SqlCommand(salaryPresentQuery, conn);
                    salaryPresentCmd.Parameters.AddWithValue("@id", employeeId);
                    salaryPresentCmd.Parameters.AddWithValue("@month", currentMonth);
                    salaryPresentCmd.Parameters.AddWithValue("@year", currentYear);

                    int salaryPresentDays = (int)salaryPresentCmd.ExecuteScalar();

                    int totalDays = DateTime.DaysInMonth(currentYear, currentMonth);

                    decimal perDaySalary = (basic + allowances) / totalDays;
                    decimal earnedSalary = perDaySalary * salaryPresentDays;
                    decimal netSalary = earnedSalary - pf - tds;

                    string insertQuery = @"INSERT INTO Salary
(EmployeeId, Month, Year, Basic, Allowances, PF, TDS, NetSalary)
                VALUES (@id, @month, @year, @basic, @allow, @pf, @tds, @net)";

                    SqlCommand insertCmd = new SqlCommand(insertQuery, conn);

                    insertCmd.Parameters.AddWithValue("@id", employeeId);
                    insertCmd.Parameters.AddWithValue("@month", currentMonth);
                    insertCmd.Parameters.AddWithValue("@year", currentYear);
                    insertCmd.Parameters.AddWithValue("@basic", basic);
                    insertCmd.Parameters.AddWithValue("@allow", allowances);
                    insertCmd.Parameters.AddWithValue("@pf", pf);
                    insertCmd.Parameters.AddWithValue("@tds", tds);
                    insertCmd.Parameters.AddWithValue("@net", netSalary);

                    insertCmd.ExecuteNonQuery();
                }
            }

            // ================= DASHBOARD DATA =================

            // PRESENT DAYS
            string presentQuery = @"SELECT COUNT(*) 
                               FROM Attendance
                               WHERE EmployeeId=@id
                               AND MONTH(LoginDate)=MONTH(GETDATE())
                               AND YEAR(LoginDate)=YEAR(GETDATE())";

            SqlCommand presentCmd = new SqlCommand(presentQuery, conn);
            presentCmd.Parameters.AddWithValue("@id", employeeId);

            int presentDays = (int)presentCmd.ExecuteScalar();
            ViewBag.PresentDays = presentDays;

            // ================= FIXED LEAVE LOGIC (DAY 08) =================

            int totalLeaveDays = 0;

            string leaveQuery = @"SELECT FromDate, ToDate 
                             FROM Leaves
                             WHERE EmployeeId=@id AND STATUS='Approved'
                             AND MONTH(FromDate)=MONTH(GETDATE())
                             AND YEAR(FromDate)=YEAR(GETDATE())";

            SqlCommand leaveCmd = new SqlCommand(leaveQuery, conn);
            leaveCmd.Parameters.AddWithValue("@id", employeeId);

            SqlDataReader leaveReader = leaveCmd.ExecuteReader();

            while (leaveReader.Read())
            {
                DateTime fromDate = Convert.ToDateTime(leaveReader["FromDate"]);
                DateTime toDate = Convert.ToDateTime(leaveReader["ToDate"]);

                for (DateTime date = fromDate; date <= toDate; date = date.AddDays(1))
                {
                    if (date.DayOfWeek != DayOfWeek.Saturday &&
                        date.DayOfWeek != DayOfWeek.Sunday)
                    {
                        totalLeaveDays++;
                    }
                }
            }

            leaveReader.Close();

            ViewBag.LeavesTaken = totalLeaveDays;

            // ================= FIXED ABSENT LOGIC =================

            int year = DateTime.Now.Year;
            int month = DateTime.Now.Month;

            // PRESENT DAYS
            string DOJQuery = @"SELECT DOJ
                    FROM Employees
                    WHERE EmployeeId = @EmployeeId";

            SqlCommand dojCmd = new SqlCommand(DOJQuery, conn);
            dojCmd.Parameters.AddWithValue("@EmployeeId", employeeId);

            object result = dojCmd.ExecuteScalar();

            DateTime doj;

            if (result != null && result != DBNull.Value)
            {
                doj = Convert.ToDateTime(result);
            }
            else
            {
                // handle missing DOJ (set default or throw error)
                doj = DateTime.MinValue;
            }

            DateTime todayDate = DateTime.Now.Date;

            int workingDays = 0;

            // Start from DOJ, not from 1st of month
            DateTime startDate = doj > new DateTime(year, month, 1)
                ? doj
                : new DateTime(year, month, 1);

            // Count working days from startDate to today
            for (DateTime date = startDate; date <= todayDate; date = date.AddDays(1))
            {
                if (date.DayOfWeek != DayOfWeek.Saturday &&
                    date.DayOfWeek != DayOfWeek.Sunday)
                {
                    workingDays++;
                }
            }

            // Calculate absent days
            int absentDays = workingDays - (presentDays + totalLeaveDays);

            if (absentDays < 0)
                absentDays = 0;

            ViewBag.AbsentDays = absentDays;

            // ================= LOGIN TIME =================

            string loginQuery = @"SELECT TOP 1 LoginTime
                             FROM Attendance
                             WHERE EmployeeId=@id
                             AND LoginDate = CAST(GETDATE() AS DATE)";

            SqlCommand loginCmd = new SqlCommand(loginQuery, conn);
            loginCmd.Parameters.AddWithValue("@id", employeeId);

            object loginTime = loginCmd.ExecuteScalar();

            if (loginTime != null)
            {
                TimeSpan time = (TimeSpan)loginTime;
                ViewBag.LoginTime = DateTime.Today.Add(time).ToString("hh:mm tt");
                ViewBag.TodayStatus = "Present";
            }
            else
            {
                ViewBag.LoginTime = "--";
                ViewBag.TodayStatus = "Absent";
            }

            /* -------------------------
               LEAVE BALANCE
            --------------------------*/

            int totalPL = 12;
            int totalCL = 8;
            int totalRH = 3;

            ViewBag.PL = totalPL - (int)new SqlCommand("SELECT COUNT(*) FROM Leaves WHERE EmployeeId=@id AND STATUS='Approved' AND LeaveType='PL'", conn)
            { Parameters = { new SqlParameter("@id", employeeId) } }.ExecuteScalar();

            ViewBag.CL = totalCL - (int)new SqlCommand("SELECT COUNT(*) FROM Leaves WHERE EmployeeId=@id AND STATUS='Approved' AND LeaveType='CL'", conn)
            { Parameters = { new SqlParameter("@id", employeeId) } }.ExecuteScalar();

            ViewBag.RH = totalRH - (int)new SqlCommand("SELECT COUNT(*) FROM Leaves WHERE EmployeeId=@id AND STATUS='Approved' AND LeaveType='RH'", conn)
            { Parameters = { new SqlParameter("@id", employeeId) } }.ExecuteScalar();

            /* -------------------------
               SALARY DISPLAY
            --------------------------*/

            string salaryQuery = @"SELECT BasicSalary + Allowances 
                               FROM Employees 
                               WHERE EmployeeId=@id";

            SqlCommand salaryCmd = new SqlCommand(salaryQuery, conn);
            salaryCmd.Parameters.AddWithValue("@id", employeeId);

            ViewBag.Salary = Convert.ToDecimal(salaryCmd.ExecuteScalar());


            // ================= RECENT NOTIFICATIONS =================
            List<string> notifications = new List<string>();

            string notifQuerys = @"SELECT TOP 5 Message 
                      FROM Notifications
                      WHERE EmployeeId=@id
                      ORDER BY CreatedDate DESC";

            SqlCommand notifCmds = new SqlCommand(notifQuerys, conn);
            notifCmds.Parameters.AddWithValue("@id", employeeId);

            SqlDataReader notifReader = notifCmds.ExecuteReader();

            while (notifReader.Read())
            {
                notifications.Add(notifReader["Message"].ToString());
            }

            notifReader.Close();

            ViewBag.RecentNotifications = notifications;

            // ================= UPCOMING PUBLIC HOLIDAYS =================
            List<Holiday> holidays = new List<Holiday>();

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

    public new ActionResult Profile()
    {
        if (Session["EmployeeId"] == null)
        {
            return RedirectToAction("Login", "Account");
        }

        int empId = Convert.ToInt32(Session["EmployeeId"]);

        Employee emp = new Employee();

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = "SELECT * FROM Employees WHERE EmployeeId=@id";

            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", empId);

            SqlDataReader reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                emp.EmployeeId = Convert.ToInt32(reader["EmployeeId"]);

                emp.FullName = reader["FullName"]?.ToString();
                emp.CurrentAddress = reader["CurrentAddress"]?.ToString();
                emp.PersonalPhone = reader["PersonalPhone"]?.ToString();

                emp.Designation = reader["Designation"]?.ToString();

                // DATE SAFE
                emp.DOJ = reader["DOJ"] == DBNull.Value
                ? (DateTime?)null
                : (DateTime)reader["DOJ"];

                // SALARY SAFE
                emp.BasicSalary = reader["BasicSalary"] != DBNull.Value
                    ? Convert.ToDecimal(reader["BasicSalary"])
                    : 0;

                // BANK SAFE
                emp.BankName = reader["BankName"]?.ToString();
                emp.AccountNumber = reader["AccountNumber"]?.ToString();
                emp.IFSCCode = reader["IFSCCode"]?.ToString();

                // EXTRA DETAILS (IMPORTANT - YOU WANTED ALL)
                emp.FatherName = reader["FatherName"]?.ToString();
                emp.MotherName = reader["MotherName"]?.ToString();
                emp.Email = reader["Email"]?.ToString();
                emp.PAN = reader["PAN"]?.ToString();
                emp.BloodGroup = reader["BloodGroup"]?.ToString();

                emp.DOB = reader["DOB"] != DBNull.Value
                    ? Convert.ToDateTime(reader["DOB"])
                    : (DateTime?)null;

                emp.MaritalStatus = reader["MaritalStatus"]?.ToString();
            }
        }

        return View(emp);
    }

    public ActionResult ApplyLeave()
    {
        if (Session["EmployeeId"] == null)
        {
            return RedirectToAction("Login", "Account");
        }

        return View();
    }
    [HttpPost]
    public ActionResult ApplyLeave(string LeaveType,
                               DateTime FromDate,
                               DateTime ToDate,
                               string Subject,
                               string Reason)
    {
        int employeeId = Convert.ToInt32(Session["EmployeeId"]);

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"INSERT INTO Leaves
                (EmployeeId, LeaveType, FromDate, ToDate, Subject, Reason, Status, AppliedDate)
                VALUES
                (@empId, @type, @from, @to, @subject, @reason, 'Pending', GETDATE())";

            SqlCommand cmd = new SqlCommand(query, conn);

            cmd.Parameters.AddWithValue("@empId", employeeId);
            cmd.Parameters.AddWithValue("@type", LeaveType);
            cmd.Parameters.AddWithValue("@from", FromDate);
            cmd.Parameters.AddWithValue("@to", ToDate);
            cmd.Parameters.AddWithValue("@subject", Subject);
            cmd.Parameters.AddWithValue("@reason", Reason);

            cmd.ExecuteNonQuery();

            string notifyQuery = @"INSERT INTO Notifications (EmployeeId, Message, IsRead, CreatedDate, Role)
VALUES (@empId, 'New leave request submitted', 0, GETDATE(), 'HR')";

            SqlCommand notifyCmd = new SqlCommand(notifyQuery, conn);

            notifyCmd.Parameters.AddWithValue("@empId", employeeId);
            notifyCmd.Parameters.AddWithValue("@msg", "New leave request submitted");

            notifyCmd.ExecuteNonQuery();
        }

        ViewBag.Message = "Leave request submitted successfully";

        return View();
    }

    public ActionResult Payslip()
    {
        if (Session["EmployeeId"] == null)
            return RedirectToAction("Login", "Account");

        int employeeId = Convert.ToInt32(Session["EmployeeId"]);

        List<Salary> payslips = new List<Salary>();

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            int currentYear = DateTime.Now.Year;

            for (int month = 1; month <= 12; month++)
            {
                string query = @"SELECT SalaryId, NetSalary 
                             FROM Salary
                             WHERE EmployeeId=@id 
                             AND Month=@month 
                             AND Year=@year";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@id", employeeId);
                cmd.Parameters.AddWithValue("@month", month);
                cmd.Parameters.AddWithValue("@year", currentYear);

                SqlDataReader reader = cmd.ExecuteReader();

                Salary sal = new Salary();

                if (reader.Read())
                {
                    sal.SalaryId = Convert.ToInt32(reader["SalaryId"]);
                    sal.NetSalary = Convert.ToDecimal(reader["NetSalary"]);
                }
                else
                {
                    // NOT GENERATED
                    sal.SalaryId = 0;
                    sal.NetSalary = 0;
                }

                sal.Month = month;
                sal.Year = currentYear;

                payslips.Add(sal);

                reader.Close();
            }
        }

        return View(payslips);
    }

    public ActionResult DownloadPayslip(int id)
    {
        if (Session["EmployeeId"] == null)
            return RedirectToAction("Login", "Account");

        Salary sal = new Salary();
        Employee emp = new Employee();

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            // SALARY
            string salaryQuery = "SELECT * FROM Salary WHERE SalaryId=@sid";
            SqlCommand salCmd = new SqlCommand(salaryQuery, conn);
            salCmd.Parameters.AddWithValue("@sid", id);

            SqlDataReader reader = salCmd.ExecuteReader();

            if (reader.Read())
            {
                sal.SalaryId = Convert.ToInt32(reader["SalaryId"]);
                sal.EmployeeId = Convert.ToInt32(reader["EmployeeId"]);
                sal.Month = Convert.ToInt32(reader["Month"]);
                sal.Year = Convert.ToInt32(reader["Year"]);
                sal.Basic = Convert.ToDecimal(reader["Basic"]);
                sal.Allowances = Convert.ToDecimal(reader["Allowances"]);
                sal.PF = Convert.ToDecimal(reader["PF"]);
                sal.TDS = Convert.ToDecimal(reader["TDS"]);
                sal.NetSalary = Convert.ToDecimal(reader["NetSalary"]);
            }
            reader.Close();

            // EMPLOYEE
            string empQuery = "SELECT * FROM Employees WHERE EmployeeId=@eid";
            SqlCommand empCmd = new SqlCommand(empQuery, conn);
            empCmd.Parameters.AddWithValue("@eid", sal.EmployeeId);

            SqlDataReader empReader = empCmd.ExecuteReader();

            if (empReader.Read())
            {
                emp.FullName = empReader["FullName"].ToString();
                //emp.Department = empReader["Department"].ToString();
                emp.Designation = empReader["Designation"].ToString();
            }
        }

        MemoryStream ms = new MemoryStream();
        Document doc = new Document(PageSize.A4, 40, 40, 40, 40);
        PdfWriter.GetInstance(doc, ms).CloseStream = false;

        doc.Open();

        // ================= HEADER =================
        Paragraph company = new Paragraph("ABC Pvt Ltd",
            FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 18));
        company.Alignment = Element.ALIGN_CENTER;
        doc.Add(company);

        Paragraph payslipTitle = new Paragraph("Employee Payslip",
            FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14));
        payslipTitle.Alignment = Element.ALIGN_CENTER;
        doc.Add(payslipTitle);

        doc.Add(new Paragraph(" "));

        // ================= EMPLOYEE DETAILS =================
        PdfPTable empTable = new PdfPTable(2);
        empTable.WidthPercentage = 100;

        empTable.AddCell("Employee Name");
        empTable.AddCell(emp.FullName);

        //empTable.AddCell("Department");
        //empTable.AddCell(emp.Department);

        empTable.AddCell("Designation");
        empTable.AddCell(emp.Designation);

        string monthName = System.Globalization.CultureInfo.CurrentCulture
                            .DateTimeFormat.GetMonthName(sal.Month);

        empTable.AddCell("Month");
        empTable.AddCell(monthName + " " + sal.Year);

        doc.Add(empTable);

        doc.Add(new Paragraph(" "));

        // ================= SALARY TABLE =================
        PdfPTable salaryTable = new PdfPTable(2);
        salaryTable.WidthPercentage = 100;

        // HEADER STYLE
        Font boldFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD);

        PdfPCell header1 = new PdfPCell(new Phrase("Earnings / Deductions", boldFont));
        header1.BackgroundColor = BaseColor.LIGHT_GRAY;
        salaryTable.AddCell(header1);

        PdfPCell header2 = new PdfPCell(new Phrase("Amount (₹)", boldFont));
        header2.BackgroundColor = BaseColor.LIGHT_GRAY;
        salaryTable.AddCell(header2);

        salaryTable.AddCell("Basic Salary");
        salaryTable.AddCell(sal.Basic.ToString());

        salaryTable.AddCell("Allowances");
        salaryTable.AddCell(sal.Allowances.ToString());

        salaryTable.AddCell("PF");
        salaryTable.AddCell("- " + sal.PF);

        salaryTable.AddCell("TDS");
        salaryTable.AddCell("- " + sal.TDS);

        // NET SALARY (highlight)
        PdfPCell netLabel = new PdfPCell(new Phrase("Net Salary", boldFont));
        netLabel.BackgroundColor = BaseColor.YELLOW;

        PdfPCell netValue = new PdfPCell(new Phrase("₹ " + sal.NetSalary, boldFont));
        netValue.BackgroundColor = BaseColor.YELLOW;

        salaryTable.AddCell(netLabel);
        salaryTable.AddCell(netValue);

        doc.Add(salaryTable);

        doc.Add(new Paragraph(" "));

        // FOOTER
        Paragraph footer = new Paragraph("This is a system generated payslip.",
            FontFactory.GetFont(FontFactory.HELVETICA, 10));
        footer.Alignment = Element.ALIGN_CENTER;
        doc.Add(footer);

        doc.Close();

        byte[] bytes = ms.ToArray();
        ms.Close();

        string monthsName = System.Globalization.CultureInfo.CurrentCulture
                    .DateTimeFormat.GetMonthName(sal.Month);

        string fileName = $"Payslip_{monthsName}_{sal.Year}.pdf";

        return File(bytes, "application/pdf", fileName);
    }

    public ActionResult GetNotifications()
    {
        if (Session["EmployeeId"] == null)
            return RedirectToAction("Login", "Account");

        int employeeId = Convert.ToInt32(Session["EmployeeId"]);

        List<Notification> list = new List<Notification>();

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"SELECT TOP 5 NotificationId, EmployeeId, Message, CreatedDate
FROM Notifications
WHERE EmployeeId = @id AND Role='Employee' AND IsRead = 0
ORDER BY CreatedDate DESC";

            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", employeeId);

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
        }

        return PartialView("_Notifications", list);
    }

    [HttpPost]
    public ActionResult MarkAsRead(int id)
    {
        int empId = Convert.ToInt32(Session["EmployeeId"]);

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"UPDATE Notifications 
                         SET IsRead = 1 
                         WHERE NotificationId = @id 
                         AND EmployeeId = @empId 
                         AND Role='Employee'";

            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@empId", empId);

            cmd.ExecuteNonQuery();
        }

        return new HttpStatusCodeResult(200);
    }

    [HttpPost]
    public ActionResult MarkAllAsRead()
    {
        int empId = Convert.ToInt32(Session["EmployeeId"]);

        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"UPDATE Notifications 
                         SET IsRead = 1 
                         WHERE EmployeeId = @empId 
                         AND Role='Employee' 
                         AND IsRead = 0";

            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@empId", empId);

            cmd.ExecuteNonQuery();
        }

        return new HttpStatusCodeResult(200);
    }
}