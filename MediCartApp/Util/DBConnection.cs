using System.Data;
using Microsoft.Data.SqlClient;

namespace MediCartApp.Util
{
    // Manages the static SqlConnection instance using the connection string from PropertyUtil
    public static class DBConnection
    {
        // Static connection variable required by Section 4.4 of the specification
        public static SqlConnection? connection;

        public static SqlConnection GetConnection()
        {
            // Create a new connection if null or disposed
            if (connection == null || string.IsNullOrEmpty(connection.ConnectionString))
            {
                string connStr = PropertyUtil.GetPropertyString();
                connection = new SqlConnection(connStr);
            }

            // Ensure the connection is open before returning it
            if (connection.State != ConnectionState.Open)
            {
                connection.Open();
            }

            return connection;
        }

        // Safely closes the static connection when the application exits
        public static void CloseConnection()
        {
            if (connection != null && connection.State != ConnectionState.Closed)
            {
                connection.Close();
            }
        }
    }
}