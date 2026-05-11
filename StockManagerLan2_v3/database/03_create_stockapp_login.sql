USE [master];
GO

IF NOT EXISTS (SELECT 1 FROM sys.sql_logins WHERE name = 'stockapp')
BEGIN
    CREATE LOGIN [stockapp] WITH PASSWORD = 'ChangeMe123!';
END
GO

ALTER LOGIN [stockapp] ENABLE;
GO

ALTER LOGIN [stockapp] WITH DEFAULT_DATABASE = [StockManagerLanDb];
GO

USE [StockManagerLanDb];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'stockapp')
BEGIN
    CREATE USER [stockapp] FOR LOGIN [stockapp];
END
GO

ALTER USER [stockapp] WITH LOGIN = [stockapp];
GO

ALTER ROLE [db_owner] ADD MEMBER [stockapp];
GO
