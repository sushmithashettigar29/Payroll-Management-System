using System.Configuration;
using System.Data.SqlClient;

namespace Payroll_Management.Helpers
{
    public class DbHelper
    {
        public static SqlConnection GetConnection()
        {
            string connectionString = ConfigurationManager
                .ConnectionStrings["PayrollDBConnection"]
                .ConnectionString;

            SqlConnection conn = new SqlConnection(connectionString);

            return conn;
        }
    }
}