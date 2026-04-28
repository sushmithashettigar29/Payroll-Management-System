using System.Web.Mvc;
using System.Data.SqlClient;
using Payroll_Management.Helpers;

public class AccountController : Controller
{
    // GET LOGIN PAGE
    public ActionResult Login()
    {
        return View();
    }

    // POST LOGIN
    [HttpPost]
    public ActionResult Login(string employeeId, string password)
    {
        using (SqlConnection conn = DbHelper.GetConnection())
        {
            conn.Open();

            string query = @"
        SELECT u.Role, e.FullName 
        FROM Users u
        INNER JOIN Employees e ON u.EmployeeId = e.EmployeeId
        WHERE u.EmployeeId=@id AND u.Password=@pass";

            SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", employeeId);
            cmd.Parameters.AddWithValue("@pass", password);

            SqlDataReader reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                string role = reader["Role"].ToString();
                string fullName = reader["FullName"].ToString();

                // STORE SESSION
                Session["EmployeeId"] = employeeId;
                Session["Role"] = role;
                Session["FullName"] = fullName;

                reader.Close();

                // ATTENDANCE AUTO LOGGING
                if (role == "Employee")
                {
                    string attendanceCheck =
                    "SELECT COUNT(*) FROM Attendance WHERE EmployeeId=@id AND LoginDate=CAST(GETDATE() AS DATE)";

                    SqlCommand checkCmd = new SqlCommand(attendanceCheck, conn);
                    checkCmd.Parameters.AddWithValue("@id", employeeId);

                    int count = (int)checkCmd.ExecuteScalar();

                    if (count == 0)
                    {
                        string insertAttendance =
                        "INSERT INTO Attendance (EmployeeId, LoginDate, LoginTime) VALUES (@id, CAST(GETDATE() AS DATE), GETDATE())";

                        SqlCommand insertCmd = new SqlCommand(insertAttendance, conn);
                        insertCmd.Parameters.AddWithValue("@id", employeeId);

                        insertCmd.ExecuteNonQuery();
                    }
                }

                // REDIRECT
                if (role == "HR")
                    return RedirectToAction("Dashboard", "HR");
                else
                    return RedirectToAction("Dashboard", "Employee");
            }
            else
            {
                ViewBag.Error = "Invalid Employee ID or Password";
                return View();
            }
        }
    }

    // LOGOUT
    public ActionResult Logout()
    {
        Session.Clear();
        return RedirectToAction("Login");
    }
}