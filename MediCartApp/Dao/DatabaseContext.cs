using System;
using Microsoft.Data.SqlClient;
using MediCartApp.Util;

namespace MediCartApp.Dao
{
    public class DatabaseContext
    {
        public SqlConnection Connection => DBConnection.GetConnection();

        public SqlTransaction BeginTransaction()
        {
            return Connection.BeginTransaction();
        }

        public SqlCommand CreateCommand(string sql, SqlTransaction? transaction = null)
        {
            var cmd = new SqlCommand(sql, Connection);
            if (transaction != null)
            {
                cmd.Transaction = transaction;
            }
            return cmd;
        }
    }
}