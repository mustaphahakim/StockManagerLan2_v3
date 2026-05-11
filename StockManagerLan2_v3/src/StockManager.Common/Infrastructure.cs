using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Data.SqlClient;

namespace StockManager.Common
{
    public static class AppConstants
    {
        public const string RoleAdmin = "Admin";
        public const string RoleUser = "User";
        public const string RoleStorekeeper = "Storekeeper";
        public const string RoleMaterialAccountant = "MaterialAccountant";
        public const string MovementIn = "IN";
        public const string MovementOut = "OUT";
        public const string MovementOutFinal = "OUT_FINAL";
        public const string MovementStatusPending = "PENDING";
        public const string MovementStatusApproved = "APPROVED";
        public const string MovementStatusRejected = "REJECTED";
    }

    public sealed class AppException : Exception
    {
        public int StatusCode { get; private set; }

        public AppException(string message, int statusCode = 400) : base(message)
        {
            StatusCode = statusCode;
        }
    }

    public sealed class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }

        public static ApiResponse<T> Ok(T data, string message = null)
        {
            return new ApiResponse<T> { Success = true, Data = data, Message = message };
        }

        public static ApiResponse<T> Fail(string message)
        {
            return new ApiResponse<T> { Success = false, Message = message };
        }
    }

    public sealed class ServerSettings
    {
        public string ListenIp { get; set; }
        public int ListenPort { get; set; }
        public string DatabaseServer { get; set; }
        public string DatabaseName { get; set; }
        public string DatabaseUser { get; set; }
        public string DatabasePassword { get; set; }
        public string DatabaseConnectionString { get; set; }
        public string BackupFolder { get; set; }

        public string BaseUrl
        {
            get
            {
                var host = ListenIp;
                if (string.IsNullOrWhiteSpace(host) || host == "0.0.0.0" || host == "*")
                {
                    host = "+";
                }

                return string.Format(CultureInfo.InvariantCulture, "http://{0}:{1}/", host, ListenPort);
            }
        }

        public string ToConnectionString()
        {
            if (!string.IsNullOrWhiteSpace(DatabaseConnectionString))
            {
                return DatabaseConnectionString;
            }

            var builder = new SqlConnectionStringBuilder
            {
                DataSource = DatabaseServer,
                InitialCatalog = DatabaseName,
                UserID = DatabaseUser,
                Password = DatabasePassword,
                IntegratedSecurity = false,
                MultipleActiveResultSets = false,
                PersistSecurityInfo = false,
                ConnectTimeout = 15,
                Encrypt = false,
                TrustServerCertificate = true
            };

            return builder.ConnectionString;
        }

        public static ServerSettings Load()
        {
            return new ServerSettings
            {
                ListenIp = ConfigurationManager.AppSettings["ListenIp"] ?? "0.0.0.0",
                ListenPort = ToInt(ConfigurationManager.AppSettings["ListenPort"], 8090),
                DatabaseServer = ConfigurationManager.AppSettings["DatabaseServer"] ?? @".\SQLEXPRESS",
                DatabaseName = ConfigurationManager.AppSettings["DatabaseName"] ?? "StockManagerLanDb",
                DatabaseUser = ConfigurationManager.AppSettings["DatabaseUser"] ?? "stockapp",
                DatabasePassword = ConfigurationManager.AppSettings["DatabasePassword"] ?? "ChangeMe123!",
                DatabaseConnectionString = ConfigurationManager.AppSettings["DatabaseConnectionString"],
                BackupFolder = ConfigurationManager.AppSettings["BackupFolder"] ?? @"C:\StockManagerLan\Backups"
            };
        }

        private static int ToInt(string value, int fallback)
        {
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : fallback;
        }
    }

    public sealed class ClientSettings
    {
        public string InstitutionName { get; set; }
        public string ServerIp { get; set; }
        public int ServerPort { get; set; }
        public string ApiBaseUrl { get; set; }
        public int ConnectionTestTimeoutSeconds { get; set; }

        public static ClientSettings Load()
        {
            var serverIp = ConfigurationManager.AppSettings["ServerIp"] ?? "127.0.0.1";
            var serverPort = ToInt(ConfigurationManager.AppSettings["ServerPort"], 8090);
            return new ClientSettings
            {
                InstitutionName = ConfigurationManager.AppSettings["InstitutionName"] ?? "مؤسسة إدارة المخزون",
                ServerIp = serverIp,
                ServerPort = serverPort,
                ApiBaseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"] ?? string.Format(CultureInfo.InvariantCulture, "http://{0}:{1}/", serverIp, serverPort),
                ConnectionTestTimeoutSeconds = ToInt(ConfigurationManager.AppSettings["ConnectionTestTimeoutSeconds"], 5)
            };
        }

        public void Save()
        {
            var configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            SetAppSetting(configuration, "InstitutionName", InstitutionName);
            SetAppSetting(configuration, "ServerIp", ServerIp);
            SetAppSetting(configuration, "ServerPort", ServerPort.ToString(CultureInfo.InvariantCulture));
            SetAppSetting(configuration, "ApiBaseUrl", ApiBaseUrl);
            SetAppSetting(configuration, "ConnectionTestTimeoutSeconds", ConnectionTestTimeoutSeconds.ToString(CultureInfo.InvariantCulture));
            configuration.Save(ConfigurationSaveMode.Modified);
            ConfigurationManager.RefreshSection("appSettings");
        }

        private static int ToInt(string value, int fallback)
        {
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : fallback;
        }

        private static void SetAppSetting(Configuration configuration, string key, string value)
        {
            if (configuration.AppSettings.Settings[key] == null)
            {
                configuration.AppSettings.Settings.Add(key, value ?? string.Empty);
            }
            else
            {
                configuration.AppSettings.Settings[key].Value = value ?? string.Empty;
            }
        }
    }

    public static class PasswordHasher
    {
        public static string CreateSalt()
        {
            var bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return Convert.ToBase64String(bytes);
        }

        public static string HashPassword(string password, string salt)
        {
            using (var derive = new Rfc2898DeriveBytes(password, Convert.FromBase64String(salt), 10000))
            {
                return Convert.ToBase64String(derive.GetBytes(32));
            }
        }

        public static bool VerifyPassword(string password, string salt, string hash)
        {
            return string.Equals(HashPassword(password, salt), hash, StringComparison.Ordinal);
        }
    }

    public static class CsvExporter
    {
        public static string Export(IEnumerable<string[]> rows)
        {
            var builder = new StringBuilder();
            foreach (var row in rows)
            {
                builder.AppendLine(string.Join(",", row.Select(Escape)));
            }

            return builder.ToString();
        }

        private static string Escape(string value)
        {
            if (value == null)
            {
                return "\"\"";
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }

    public sealed class SessionInfo
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public string RoleName { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public static class SessionStore
    {
        private static readonly ConcurrentDictionary<string, SessionInfo> Sessions = new ConcurrentDictionary<string, SessionInfo>();

        public static string Create(SessionInfo info)
        {
            var token = Guid.NewGuid().ToString("N");
            info.CreatedAtUtc = DateTime.UtcNow;
            Sessions[token] = info;
            return token;
        }

        public static SessionInfo Get(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            SessionInfo session;
            Sessions.TryGetValue(token, out session);
            return session;
        }

        public static void Remove(string token)
        {
            SessionInfo ignored;
            Sessions.TryRemove(token, out ignored);
        }
    }

    public static class FileSystemHelper
    {
        public static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }
    }

    public static class AppLogger
    {
        private static readonly object SyncRoot = new object();

        public static void Info(string area, string message)
        {
            Write("INFO", area, message, null);
        }

        public static void Error(string area, string message, Exception exception)
        {
            Write("ERROR", area, message, exception);
        }

        private static void Write(string level, string area, string message, Exception exception)
        {
            try
            {
                var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "stockmanager.log");
                var builder = new StringBuilder();
                builder.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] [{2}] [T{3}] {4}",
                    DateTime.Now,
                    level,
                    area,
                    Thread.CurrentThread.ManagedThreadId,
                    message);

                if (exception != null)
                {
                    builder.AppendLine();
                    builder.Append(exception);
                }

                lock (SyncRoot)
                {
                    File.AppendAllText(path, builder.ToString() + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
                // Logging must never crash the app.
            }
        }
    }
}
