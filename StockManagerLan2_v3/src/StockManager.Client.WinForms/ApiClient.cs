using Newtonsoft.Json;
using StockManager.Common;
using StockManager.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace StockManager.Client.WinForms
{
    public sealed class ApiClient
    {
        private readonly ClientSettings _settings;
        private string _token;

        public ApiClient(ClientSettings settings)
        {
            _settings = settings;
        }

        public LoginResponse Login(string username, string password)
        {
            var response = Send<LoginRequest, LoginResponse>("api/auth/login", "POST", new LoginRequest { Username = username, Password = password });
            _token = response.Token;
            return response;
        }

        public bool Ping()
        {
            try
            {
                var request = CreateRequest("api/settings/ping", "GET");
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    var payload = JsonConvert.DeserializeObject<ApiResponse<string>>(reader.ReadToEnd());
                    return payload != null && payload.Success;
                }
            }
            catch
            {
                return false;
            }
        }

        public DashboardSummaryDto GetDashboard() { return Send<object, DashboardSummaryDto>("api/dashboard/summary", "GET", null); }
        public List<ProductDto> GetProducts(ProductFilterRequest filter) { return Send<object, List<ProductDto>>(BuildQuery("api/products", filter), "GET", null); }
        public async Task<List<StockMovementDto>> GetMovementsByDateRangeAsync(string token, DateTime dateFrom, DateTime dateTo, string type)
        {
            return await Task.Run(() =>
            {
                var allMovements = new List<StockMovementDto>();

                if (string.Equals(type, "in", StringComparison.OrdinalIgnoreCase))
                {
                    // الدخول = استلام + إرجاع إلى المخزن — كلاهما نوع IN
                    var filter = new MovementFilterRequest
                    {
                        DateFrom = dateFrom.Date,
                        DateTo = dateTo.Date,
                        MovementType = "IN",
                        Status = "APPROVED"
                    };
                    allMovements = GetMovements(filter) ?? new List<StockMovementDto>();
                }
                else if (string.Equals(type, "out", StringComparison.OrdinalIgnoreCase))
                {
                    // الخروج = إخراج إلى المصالح (OUT) + إخراج نهائي (OUT_FINAL) + تخصيص (OUT)
                    var filterOut = new MovementFilterRequest
                    {
                        DateFrom = dateFrom.Date,
                        DateTo = dateTo.Date,
                        MovementType = "OUT",
                        Status = "APPROVED"
                    };
                    var filterOutFinal = new MovementFilterRequest
                    {
                        DateFrom = dateFrom.Date,
                        DateTo = dateTo.Date,
                        MovementType = "OUT_FINAL",
                        Status = "APPROVED"
                    };
                    var outMovements = GetMovements(filterOut) ?? new List<StockMovementDto>();
                    var outFinalMovements = GetMovements(filterOutFinal) ?? new List<StockMovementDto>();
                    allMovements = outMovements.Concat(outFinalMovements)
                        .OrderBy(m => m.MovementDate)
                        .ToList();
                }

                return allMovements;
            });
        }
        public ProductDto CreateProduct(CreateProductRequest request) { return Send<CreateProductRequest, ProductDto>("api/products", "POST", request); }
        public ProductDto UpdateProduct(UpdateProductRequest request) { return Send<UpdateProductRequest, ProductDto>("api/products/" + request.ProductId, "PUT", request); }
        public void DeleteProduct(int productId) { Send<object, string>("api/products/" + productId, "DELETE", null); }
        public void AddStock(StockMovementRequest request) { Send<StockMovementRequest, string>("api/stock/in", "POST", request); }
        public void RemoveStock(StockMovementRequest request) { Send<StockMovementRequest, string>("api/stock/out", "POST", request); }
        public StockMovementDto CreateMovement(StockMovementRequest request) { return Send<StockMovementRequest, StockMovementDto>("api/movements", "POST", request); }
        public void DeleteAllMovements() { Send<object, string>("api/movements", "DELETE", null); }
        public StockMovementDto ApproveMovement(int movementId, MovementDecisionRequest request) { return Send<MovementDecisionRequest, StockMovementDto>("api/movements/" + movementId.ToString(CultureInfo.InvariantCulture) + "/approve", "POST", request); }
        public StockMovementDto RejectMovement(int movementId, MovementDecisionRequest request) { return Send<MovementDecisionRequest, StockMovementDto>("api/movements/" + movementId.ToString(CultureInfo.InvariantCulture) + "/reject", "POST", request); }
        public void DeleteMovement(int movementId) { Send<object, string>("api/movements/" + movementId.ToString(CultureInfo.InvariantCulture), "DELETE", null); }
        public List<StockMovementDto> GetMovements(MovementFilterRequest filter) { return Send<object, List<StockMovementDto>>(BuildQuery("api/movements", filter), "GET", null); }
        public List<UserDto> GetUsers() { return Send<object, List<UserDto>>("api/users", "GET", null); }
        public UserDto CreateUser(CreateUserRequest request) { return Send<CreateUserRequest, UserDto>("api/users", "POST", request); }
        public List<ProductDto> GetLowStock() { return Send<object, List<ProductDto>>("api/reports/low-stock", "GET", null); }

        public Tuple<List<LookupItemDto>, List<LookupItemDto>> GetLookups()
        {
            var payload = Send<object, LookupPayload>("api/settings/lookups", "GET", null);
            return new Tuple<List<LookupItemDto>, List<LookupItemDto>>(payload.Categories, payload.Units);
        }

        public string CreateBackup(string fileName)
        {
            return Send<BackupRequest, string>("api/backup/create", "POST", new BackupRequest { BackupFileName = fileName });
        }

        public void RestoreBackup(string fullPath)
        {
            Send<RestoreRequest, string>("api/backup/restore", "POST", new RestoreRequest { BackupFullPath = fullPath });
        }

        public void DownloadProductsCsv(string outputPath, ProductFilterRequest filter)
        {
            DownloadFile(BuildQuery("api/reports/products", filter), outputPath);
        }

        public void DownloadMovementsCsv(string outputPath, MovementFilterRequest filter)
        {
            DownloadFile(BuildQuery("api/reports/movements", filter), outputPath);
        }

        private TResponse Send<TRequest, TResponse>(string relativeUrl, string method, TRequest body)
        {
            var request = CreateRequest(relativeUrl, method);
            if (body != null)
            {
                var json = JsonConvert.SerializeObject(body);
                using (var stream = request.GetRequestStream())
                {
                    var bytes = Encoding.UTF8.GetBytes(json);
                    stream.Write(bytes, 0, bytes.Length);
                }
            }

            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    var content = reader.ReadToEnd();
                    var payload = JsonConvert.DeserializeObject<ApiResponse<TResponse>>(content);
                    if (payload == null || !payload.Success)
                    {
                        throw new Exception(payload == null ? "تعذر قراءة استجابة الخادم." : payload.Message);
                    }
                    return payload.Data;
                }
            }
            catch (WebException ex)
            {
                var message = "تعذر الاتصال بالخادم.";
                if (ex.Response != null)
                {
                    var httpResponse = ex.Response as HttpWebResponse;
                    using (var response = ex.Response)
                    using (var reader = new StreamReader(response.GetResponseStream()))
                    {
                        var content = reader.ReadToEnd();
                        try
                        {
                            var payload = JsonConvert.DeserializeObject<ApiResponse<string>>(content);
                            if (payload != null && !string.IsNullOrWhiteSpace(payload.Message))
                            {
                                message = payload.Message;
                            }
                            else
                            {
                                var genericPayload = JsonConvert.DeserializeObject<GenericErrorResponse>(content);
                                if (genericPayload != null)
                                {
                                    if (!string.IsNullOrWhiteSpace(genericPayload.ExceptionMessage))
                                    {
                                        message = string.IsNullOrWhiteSpace(genericPayload.Message)
                                            ? genericPayload.ExceptionMessage
                                            : genericPayload.Message + Environment.NewLine + genericPayload.ExceptionMessage;
                                    }
                                    else if (!string.IsNullOrWhiteSpace(genericPayload.Message))
                                    {
                                        message = genericPayload.Message;
                                    }
                                }
                            }
                        }
                        catch
                        {
                            message = content;
                        }

                        if (string.IsNullOrWhiteSpace(message))
                        {
                            if (httpResponse != null && httpResponse.StatusCode == HttpStatusCode.Forbidden)
                            {
                                message = "ليس لديك صلاحية لتنفيذ هذه العملية.";
                            }
                            else if (httpResponse != null && httpResponse.StatusCode == HttpStatusCode.Unauthorized)
                            {
                                message = "الجلسة غير صالحة. يرجى تسجيل الدخول من جديد.";
                            }
                            else
                            {
                                message = "تعذر قراءة رسالة الخطأ من الخادم.";
                            }
                        }
                    }
                }
                throw new Exception(message, ex);
            }
        }

        private void DownloadFile(string relativeUrl, string outputPath)
        {
            var request = CreateRequest(relativeUrl, "GET");
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var file = File.Create(outputPath))
            {
                stream.CopyTo(file);
            }
        }

        private HttpWebRequest CreateRequest(string relativeUrl, string method)
        {
            var request = (HttpWebRequest)WebRequest.Create(new Uri(new Uri(_settings.ApiBaseUrl), relativeUrl));
            request.Method = method;
            request.ContentType = "application/json; charset=utf-8";
            request.Accept = "application/json";
            request.Timeout = _settings.ConnectionTestTimeoutSeconds * 1000;
            if (!string.IsNullOrWhiteSpace(_token))
            {
                request.Headers["Authorization"] = "Bearer " + _token;
            }
            return request;
        }

        private static string BuildQuery(string path, object filter)
        {
            if (filter == null) return path;

            var pairs = new List<string>();
            foreach (var property in filter.GetType().GetProperties())
            {
                var value = property.GetValue(filter, null);
                if (value == null) continue;
                var text = value is DateTime
                    ? ((DateTime)value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : Convert.ToString(value, CultureInfo.InvariantCulture);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    pairs.Add(Uri.EscapeDataString(property.Name) + "=" + Uri.EscapeDataString(text));
                }
            }
            return pairs.Count == 0 ? path : path + "?" + string.Join("&", pairs);
        }

        private sealed class LookupPayload
        {
            public List<LookupItemDto> Categories { get; set; }
            public List<LookupItemDto> Units { get; set; }
        }

        private sealed class GenericErrorResponse
        {
            public string Message { get; set; }
            public string ExceptionMessage { get; set; }
        }
    }
}
