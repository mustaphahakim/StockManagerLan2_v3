@echo off
setlocal

set ROOT=%~dp0..
set OUT=%ROOT%\delivery\StockManager

echo Preparing portable distribution...

if exist "%OUT%" (
  rmdir /s /q "%OUT%"
)

mkdir "%OUT%\Server\App"
mkdir "%OUT%\Client\Portable"
mkdir "%OUT%\Database"
mkdir "%OUT%\Docs"

echo Copying server files...
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\StockManager.Server.Service.exe" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\StockManager.Server.Service.exe.config" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\StockManager.Business.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\StockManager.Common.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\StockManager.Data.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\StockManager.Models.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\Microsoft.Owin.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\Microsoft.Owin.Host.HttpListener.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\Microsoft.Owin.Hosting.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\Newtonsoft.Json.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\Owin.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\System.Configuration.ConfigurationManager.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\System.Diagnostics.EventLog.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\System.Net.Http.Formatting.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\System.Security.Principal.Windows.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\System.ServiceProcess.ServiceController.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\System.Web.Http.dll" "%OUT%\Server\App\" >nul
copy "%ROOT%\src\StockManager.Server.Service\bin\Release\net48\System.Web.Http.Owin.dll" "%OUT%\Server\App\" >nul

echo Copying client files...
copy "%ROOT%\src\StockManager.Client.WinForms\bin\Release\net48\StockManager.Client.WinForms.exe" "%OUT%\Client\Portable\" >nul
copy "%ROOT%\src\StockManager.Client.WinForms\bin\Release\net48\StockManager.Client.WinForms.exe.config" "%OUT%\Client\Portable\" >nul
copy "%ROOT%\src\StockManager.Client.WinForms\bin\Release\net48\StockManager.Common.dll" "%OUT%\Client\Portable\" >nul
copy "%ROOT%\src\StockManager.Client.WinForms\bin\Release\net48\StockManager.Models.dll" "%OUT%\Client\Portable\" >nul
copy "%ROOT%\src\StockManager.Client.WinForms\bin\Release\net48\Newtonsoft.Json.dll" "%OUT%\Client\Portable\" >nul
copy "%ROOT%\src\StockManager.Client.WinForms\bin\Release\net48\System.Configuration.ConfigurationManager.dll" "%OUT%\Client\Portable\" >nul

echo Copying database scripts...
copy "%ROOT%\database\01_create_database.sql" "%OUT%\Database\" >nul
copy "%ROOT%\database\02_seed_sample_data.sql" "%OUT%\Database\" >nul
copy "%ROOT%\database\03_create_stockapp_login.sql" "%OUT%\Database\" >nul

echo Copying documentation...
copy "%ROOT%\docs\QUICK_START_AR.md" "%OUT%\Docs\" >nul
copy "%ROOT%\docs\SERVER_SETUP_AR.md" "%OUT%\Docs\" >nul
copy "%ROOT%\docs\CLIENT_SETUP_AR.md" "%OUT%\Docs\" >nul
copy "%ROOT%\docs\DELIVERY_STRUCTURE_AR.md" "%OUT%\Docs\" >nul

echo Distribution prepared successfully:
echo %OUT%
endlocal
