using System;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace MediCartApp.Util
{
    public static class PropertyUtil
    {
        public static string GetPropertyString()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            string host = config["DatabaseConfig:HostName"] ?? string.Empty;
            string port = config["DatabaseConfig:Port"] ?? string.Empty;
            string dbName = config["DatabaseConfig:DatabaseName"] ?? string.Empty;
            string user = config["DatabaseConfig:Username"] ?? string.Empty;
            string pass = config["DatabaseConfig:Password"] ?? string.Empty;
            bool trusted = bool.TryParse(config["DatabaseConfig:TrustedConnection"], out bool t) && t;

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(dbName))
                throw new InvalidOperationException("DatabaseConfig:HostName and DatabaseConfig:DatabaseName must be configured.");

            string server = string.IsNullOrWhiteSpace(port) ? host : $"{host},{port}";

            if (trusted)
            {
                return $"Server={server};Database={dbName};Trusted_Connection=True;TrustServerCertificate=True;";
            }

            return $"Server={server};Database={dbName};User Id={user};Password={pass};TrustServerCertificate=True;";
        }
    }
}