using Microsoft.Owin.Builder;
using Newtonsoft.Json;
using Nowin;
using Owin;
using StockManager.Business;
using StockManager.Common;
using StockManager.Data;
using StockManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.ServiceProcess;
using System.Web.Http;
using System.Web.Http.Filters;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace StockManager.Server.Service
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (Environment.UserInteractive)
            {
                using (var host = new StockServerHost())
                {
                    host.Start();
                    Console.WriteLine("StockManager LAN server is running. Press Enter to stop.");
                    Console.ReadLine();
                }
            }
            else
            {
                ServiceBase.Run(new StockWindowsService());
            }
        }
    }

    public sealed class StockWindowsService : ServiceBase
    {
        private StockServerHost _host;

        public StockWindowsService()
        {
            ServiceName = "StockManagerLanService";
        }

        protected override void OnStart(string[] args)
        {
            _host = new StockServerHost();
            _host.Start();
        }

        protected override void OnStop()
        {
            if (_host != null)
            {
                _host.Dispose();
                _host = null;
            }
        }
    }

    public sealed class StockServerHost : IDisposable
    {
        private IDisposable _server;
        private readonly ServerSettings _settings;

        public StockServerHost()
        {
            _settings = ServerSettings.Load();
            AppLogger.Info(
                "SERVER",
                string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    "Loaded settings from config file '{0}'. Listen={1} DatabaseServer={2} DatabaseName={3} DatabaseUser={4}",
                    AppDomain.CurrentDomain.SetupInformation.ConfigurationFile,
                    _settings.BaseUrl,
                    _settings.DatabaseServer,
                    _settings.DatabaseName,
                    _settings.DatabaseUser));
        }

        public void Start()
        {
            AppLogger.Info("SERVER", "Starting web host.");
            var appBuilder = new AppBuilder();
            Startup.Configure(appBuilder, _settings);
            var app = (Func<IDictionary<string, object>, Task>)appBuilder.Build(typeof(Func<IDictionary<string, object>, Task>));
            _server = ServerBuilder
                .New()
                .SetAddress(ResolveListenAddress(_settings.ListenIp))
                .SetPort(_settings.ListenPort)
                .SetOwinApp(app)
                .Start();
            AppLogger.Info("SERVER", "Web host started successfully.");
        }

        public void Dispose()
        {
            if (_server != null)
            {
                _server.Dispose();
                _server = null;
            }
        }

        private static IPAddress ResolveListenAddress(string listenIp)
        {
            if (string.IsNullOrWhiteSpace(listenIp) || listenIp == "*" || listenIp == "0.0.0.0")
            {
                return IPAddress.Any;
            }

            IPAddress address;
            if (IPAddress.TryParse(listenIp, out address))
            {
                return address;
            }

            throw new InvalidOperationException("ListenIp is not a valid IP address: " + listenIp);
        }
    }

    public static class Startup
    {
        public static void Configure(IAppBuilder appBuilder, ServerSettings settings)
        {
            var repository = new InventoryRepository(new SqlDatabase(settings.ToConnectionString()));
            repository.EnsureMovementWorkflowSchema();
            var service = new InventoryService(repository, settings);
            var config = new HttpConfiguration();

            config.DependencyResolver = new SimpleResolver(service);
            config.MapHttpAttributeRoutes();
            config.Formatters.JsonFormatter.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
            config.Formatters.JsonFormatter.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
            config.MessageHandlers.Add(new ErrorHandler());
            config.MessageHandlers.Add(new CorsHandler());
            config.Filters.Add(new ApiExceptionFilter());

            appBuilder.UseWebApi(config);
        }
    }

    public sealed class CorsHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Options)
            {
                var response = request.CreateResponse(HttpStatusCode.OK);
                AddCorsHeaders(response);
                return response;
            }

            var result = await base.SendAsync(request, cancellationToken);
            AddCorsHeaders(result);
            return result;
        }

        private static void AddCorsHeaders(HttpResponseMessage response)
        {
            if (!response.Headers.Contains("Access-Control-Allow-Origin"))
            {
                response.Headers.Add("Access-Control-Allow-Origin", "*");
            }

            if (!response.Headers.Contains("Access-Control-Allow-Headers"))
            {
                response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Authorization");
            }

            if (!response.Headers.Contains("Access-Control-Allow-Methods"))
            {
                response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, PUT, DELETE, OPTIONS");
            }
        }
    }

    public sealed class SimpleResolver : System.Web.Http.Dependencies.IDependencyResolver
    {
        private readonly InventoryService _service;

        public SimpleResolver(InventoryService service)
        {
            _service = service;
        }

        public object GetService(Type serviceType)
        {
            if (serviceType == typeof(AuthController)) return new AuthController(_service);
            if (serviceType == typeof(DashboardController)) return new DashboardController(_service);
            if (serviceType == typeof(ProductsController)) return new ProductsController(_service);
            if (serviceType == typeof(MovementsController)) return new MovementsController(_service);
            if (serviceType == typeof(ReportsController)) return new ReportsController(_service);
            if (serviceType == typeof(UsersController)) return new UsersController(_service);
            if (serviceType == typeof(SettingsController)) return new SettingsController(_service);
            if (serviceType == typeof(BackupController)) return new BackupController(_service);
            return null;
        }

        public IEnumerable<object> GetServices(Type serviceType) { return Enumerable.Empty<object>(); }
        public System.Web.Http.Dependencies.IDependencyScope BeginScope() { return this; }
        public void Dispose() { }
    }

    public sealed class ErrorHandler : DelegatingHandler
    {
        protected override async System.Threading.Tasks.Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, System.Threading.CancellationToken cancellationToken)
        {
            try
            {
                return await base.SendAsync(request, cancellationToken);
            }
            catch (AppException ex)
            {
                AppLogger.Error("API", "Application exception during request processing.", ex);
                return request.CreateResponse((HttpStatusCode)ex.StatusCode, ApiResponse<string>.Fail(ex.Message));
            }
            catch (Exception ex)
            {
                AppLogger.Error("API", "Unhandled exception during request processing.", ex);
                return request.CreateResponse(HttpStatusCode.InternalServerError, ApiResponse<string>.Fail("حدث خطأ غير متوقع: " + ex.Message));
            }
        }
    }

    public sealed class ApiExceptionFilter : ExceptionFilterAttribute
    {
        public override void OnException(HttpActionExecutedContext actionExecutedContext)
        {
            var appException = actionExecutedContext.Exception as AppException;
            if (appException != null)
            {
                AppLogger.Error("API", "Application exception handled by exception filter.", appException);
                actionExecutedContext.Response = actionExecutedContext.Request.CreateResponse(
                    (HttpStatusCode)appException.StatusCode,
                    ApiResponse<string>.Fail(appException.Message));
                return;
            }

            AppLogger.Error("API", "Unhandled exception handled by exception filter.", actionExecutedContext.Exception);
            actionExecutedContext.Response = actionExecutedContext.Request.CreateResponse(
                HttpStatusCode.InternalServerError,
                ApiResponse<string>.Fail("حدث خطأ غير متوقع: " + actionExecutedContext.Exception.Message));
        }
    }

    public abstract class BaseApiController : ApiController
    {
        protected readonly InventoryService Service;

        protected BaseApiController(InventoryService service)
        {
            Service = service;
        }

        protected SessionInfo RequireSession()
        {
            IEnumerable<string> values;
            if (!Request.Headers.TryGetValues("Authorization", out values))
            {
                throw new AppException("يلزم تسجيل الدخول أولاً.", 401);
            }

            var token = values.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new AppException("رمز الجلسة غير موجود.", 401);
            }

            token = token.Replace("Bearer", string.Empty).Trim();
            return InventoryService.EnsureSession(token);
        }

        protected IHttpActionResult OkResponse<T>(T data, string message = null)
        {
            return Ok(ApiResponse<T>.Ok(data, message));
        }
    }

    [RoutePrefix("api/auth")]
    public sealed class AuthController : BaseApiController
    {
        public AuthController(InventoryService service) : base(service) { }

        [HttpPost, Route("login")]
        public IHttpActionResult Login([FromBody] LoginRequest request)
        {
            return OkResponse(Service.Login(request), "تم تسجيل الدخول بنجاح.");
        }
    }

    [RoutePrefix("api/dashboard")]
    public sealed class DashboardController : BaseApiController
    {
        public DashboardController(InventoryService service) : base(service) { }

        [HttpGet, Route("summary")]
        public IHttpActionResult GetSummary()
        {
            RequireSession();
            return OkResponse(Service.GetDashboardSummary());
        }
    }

    [RoutePrefix("api/products")]
    public sealed class ProductsController : BaseApiController
    {
        public ProductsController(InventoryService service) : base(service) { }

        [HttpGet, Route("")]
        public IHttpActionResult Get([FromUri] ProductFilterRequest filter)
        {
            RequireSession();
            return OkResponse(Service.GetProducts(filter));
        }

        [HttpPost, Route("")]
        public IHttpActionResult Create([FromBody] CreateProductRequest request)
        {
            return OkResponse(Service.CreateProduct(request, RequireSession()), "تمت إضافة المنتج.");
        }

        [HttpPut, Route("{id:int}")]
        public IHttpActionResult Update(int id, [FromBody] UpdateProductRequest request)
        {
            var session = RequireSession();
            request.ProductId = id;
            return OkResponse(Service.UpdateProduct(request, session), "تم تعديل المنتج.");
        }

        [HttpDelete, Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            Service.DeleteProduct(id, RequireSession());
            return OkResponse("OK", "تم حذف المنتج.");
        }
    }

    [RoutePrefix("api/stock")]
    public sealed class MovementsController : BaseApiController
    {
        public MovementsController(InventoryService service) : base(service) { }

        [HttpGet, Route("~/api/movements")]
        public IHttpActionResult GetMovements([FromUri] MovementFilterRequest filter)
        {
            RequireSession();
            return OkResponse(Service.GetMovements(filter));
        }

        [HttpPost, Route("~/api/movements")]
        public IHttpActionResult CreateMovement([FromBody] StockMovementRequest request)
        {
            return OkResponse(Service.CreateMovement(request, RequireSession()), "تم إنشاء الحركة وهي في انتظار المصادقة.");
        }

        [HttpDelete, Route("~/api/movements")]
        public IHttpActionResult DeleteAllMovements()
        {
            Service.DeleteAllMovements(RequireSession());
            return OkResponse("OK", "تم مسح سجل الحركات.");
        }

        [HttpDelete, Route("~/api/movements/{movementId:int}")]
        public IHttpActionResult DeleteMovement(int movementId)
        {
            Service.DeleteMovement(movementId, RequireSession());
            return OkResponse("OK", "تم حذف الحركة.");
        }

        [HttpPost, Route("~/api/movements/{movementId:int}/approve")]
        public IHttpActionResult ApproveMovement(int movementId, [FromBody] MovementDecisionRequest request)
        {
            request = request ?? new MovementDecisionRequest();
            request.MovementId = movementId;
            return OkResponse(Service.ApproveMovement(request, RequireSession()), "تمت المصادقة على الحركة.");
        }

        [HttpPost, Route("~/api/movements/{movementId:int}/reject")]
        public IHttpActionResult RejectMovement(int movementId, [FromBody] MovementDecisionRequest request)
        {
            request = request ?? new MovementDecisionRequest();
            request.MovementId = movementId;
            return OkResponse(Service.RejectMovement(request, RequireSession()), "تم رفض الحركة.");
        }

        [HttpPost, Route("in")]
        public IHttpActionResult StockIn([FromBody] StockMovementRequest request)
        {
            Service.AddStock(request, RequireSession());
            return OkResponse("OK", "تم إدخال الكمية بنجاح.");
        }

        [HttpPost, Route("out")]
        public IHttpActionResult StockOut([FromBody] StockMovementRequest request)
        {
            Service.RemoveStock(request, RequireSession());
            return OkResponse("OK", "تم إخراج الكمية بنجاح.");
        }
    }

    [RoutePrefix("api/reports")]
    public sealed class ReportsController : BaseApiController
    {
        public ReportsController(InventoryService service) : base(service) { }

        [HttpGet, Route("low-stock")]
        public IHttpActionResult LowStock()
        {
            RequireSession();
            return OkResponse(Service.GetProducts(new ProductFilterRequest { LowStockOnly = true }));
        }

        [HttpGet, Route("products")]
        public HttpResponseMessage Products([FromUri] ProductFilterRequest filter)
        {
            RequireSession();
            return BuildCsvResponse(Service.ExportProductsCsv(filter), "products-report.csv");
        }

        [HttpGet, Route("movements")]
        public HttpResponseMessage Movements([FromUri] MovementFilterRequest filter)
        {
            RequireSession();
            return BuildCsvResponse(Service.ExportMovementsCsv(filter), "movements-report.csv");
        }

        private HttpResponseMessage BuildCsvResponse(string content, string fileName)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK);
            var utf8WithBom = new UTF8Encoding(true);
            var csvBytes = utf8WithBom.GetPreamble().Concat(utf8WithBom.GetBytes(content ?? string.Empty)).ToArray();
            response.Content = new ByteArrayContent(csvBytes);
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
            response.Content.Headers.ContentType.CharSet = utf8WithBom.WebName;
            response.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = fileName };
            return response;
        }
    }

    [RoutePrefix("api/users")]
    public sealed class UsersController : BaseApiController
    {
        public UsersController(InventoryService service) : base(service) { }

        [HttpGet, Route("")]
        public IHttpActionResult Get()
        {
            return OkResponse(Service.GetUsers(RequireSession()));
        }

        [HttpPost, Route("")]
        public IHttpActionResult Create([FromBody] CreateUserRequest request)
        {
            return OkResponse(Service.CreateUser(request, RequireSession()), "تم إنشاء المستخدم.");
        }
    }

    [RoutePrefix("api/settings")]
    public sealed class SettingsController : BaseApiController
    {
        public SettingsController(InventoryService service) : base(service) { }

        [HttpGet, Route("lookups")]
        public IHttpActionResult Lookups()
        {
            RequireSession();
            var payload = new
            {
                Categories = Service.GetCategories(),
                Units = Service.GetUnits()
            };
            return OkResponse(payload);
        }

        [HttpGet, Route("ping")]
        public IHttpActionResult Ping()
        {
            return OkResponse("PONG", "الخادم يعمل.");
        }
    }

    [RoutePrefix("api/backup")]
    public sealed class BackupController : BaseApiController
    {
        public BackupController(InventoryService service) : base(service) { }

        [HttpPost, Route("create")]
        public IHttpActionResult Create([FromBody] BackupRequest request)
        {
            return OkResponse(Service.CreateBackup(request, RequireSession()), "تم إنشاء نسخة احتياطية.");
        }

        [HttpPost, Route("restore")]
        public IHttpActionResult Restore([FromBody] RestoreRequest request)
        {
            Service.RestoreBackup(request, RequireSession());
            return OkResponse("OK", "تم استرجاع النسخة الاحتياطية.");
        }
    }
}
