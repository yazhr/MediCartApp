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

            string host = config["DatabaseConfig:HostName"] ?? "LAPTOP-1F3GHP9S";
            string port = config["DatabaseConfig:Port"] ?? "";
            string dbName = config["DatabaseConfig:DatabaseName"] ?? "MediCartDB";
            string user = config["DatabaseConfig:Username"] ?? "";
            string pass = config["DatabaseConfig:Password"] ?? "";
            bool trusted = bool.TryParse(config["DatabaseConfig:TrustedConnection"], out bool t) ? t : true;

            string server = string.IsNullOrWhiteSpace(port) ? host : $"{host},{port}";

            if (trusted)
            {
                return $"Server={server};Database={dbName};Trusted_Connection=True;TrustServerCertificate=True;";
            }

            return $"Server={server};Database={dbName};User Id={user};Password={pass};TrustServerCertificate=True;";
        }
    }
}