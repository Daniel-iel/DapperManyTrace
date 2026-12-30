IF DB_ID(N'datatrace') IS NULL
BEGIN
    CREATE DATABASE datatrace;
END;
GO

USE datatrace;
GO

IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customers
    (
        Id INT NOT NULL PRIMARY KEY,
        Name NVARCHAR(200) NOT NULL
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Id = 1)
BEGIN
    INSERT INTO dbo.Customers (Id, Name) VALUES (1, N'Ada');
END;
GO
