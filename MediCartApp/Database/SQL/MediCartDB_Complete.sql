
--MEDICART DATABASE - COMPLETE SINGLE SQL SERVER SCRIPT
-- QUESTION 1: Create the MediCartDB database

IF DB_ID(N'MediCartDB') IS NULL
BEGIN
    CREATE DATABASE MediCartDB;
    PRINT 'MediCartDB database created.';
END
ELSE
BEGIN
    PRINT 'MediCartDB database already exists.';
END
GO

USE MediCartDB;
GO

-- QUESTION 2: Create all six tables with required
-- columns, primary keys, foreign keys and constraints

-- 2.1 Create Customer table

IF OBJECT_ID(N'dbo.Customer', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customer
    (
        CustomerID INT IDENTITY(1,1) PRIMARY KEY,
        FirstName NVARCHAR(50) NOT NULL,
        LastName NVARCHAR(50) NOT NULL,
        Email NVARCHAR(100) NOT NULL UNIQUE,
        Address NVARCHAR(200) NULL
    );
END
GO

-- 2.2 Create Warehous table

IF OBJECT_ID(N'dbo.Warehous', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Warehous
    (
        WarehouseID INT IDENTITY(1,1) PRIMARY KEY,
        WarehouseName NVARCHAR(100) NOT NULL,
        City NVARCHAR(50) NOT NULL
    );
END
GO

IF OBJECT_ID(N'dbo.Warehous') IS NULL AND OBJECT_ID(N'dbo.Warehouse', N'U') IS NOT NULL
BEGIN
    EXEC(N'CREATE VIEW dbo.Warehous AS SELECT WarehouseID, WarehouseName, City FROM dbo.Warehouse;');
END
GO

-- 2.3 Create Medicine table

IF OBJECT_ID(N'dbo.Medicine', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Medicine
    (
        MedicineID INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        RequiresPrescription BIT NOT NULL
            CONSTRAINT DF_Medicine_RequiresPrescription DEFAULT (0),
        Price DECIMAL(10,2) NOT NULL
            CONSTRAINT CK_Medicine_Price CHECK (Price >= 0),
        ExpiryDate DATE NOT NULL,
        WarehouseID INT NULL
    );
END
GO

-- 2.4 Create Stock table

IF OBJECT_ID(N'dbo.Stock', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Stock
    (
        StockID INT IDENTITY(1,1) PRIMARY KEY,
        MedicineID INT NOT NULL,
        WarehouseID INT NOT NULL,
        QuantityAvailable INT NOT NULL
            CONSTRAINT CK_Stock_Quantity CHECK (QuantityAvailable >= 0),

        CONSTRAINT FK_Stock_Medicine
            FOREIGN KEY (MedicineID)
            REFERENCES dbo.Medicine(MedicineID),

        CONSTRAINT FK_Stock_Warehous
            FOREIGN KEY (WarehouseID)
            REFERENCES dbo.Warehous(WarehouseID)
    );
END
GO

-- 2.5 Create Prescription table

IF OBJECT_ID(N'dbo.Prescription', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Prescription
    (
        PrescriptionID INT IDENTITY(1,1) PRIMARY KEY,
        CustomerID INT NOT NULL,
        DocumentPath NVARCHAR(200) NULL,
        VerifiedBy INT NULL,
        VerifiedOn DATE NULL,
        Status NVARCHAR(20) NOT NULL
            CONSTRAINT DF_Prescription_Status DEFAULT (N'Pending'),

        CONSTRAINT FK_Prescription_Customer
            FOREIGN KEY (CustomerID)
            REFERENCES dbo.Customer(CustomerID)
    );
END
GO

-- 2.6 Create Order table

IF OBJECT_ID(N'dbo.[Order]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[Order]
    (
        OrderID INT IDENTITY(1,1) PRIMARY KEY,
        CustomerID INT NOT NULL,
        OrderDate DATETIME2 NOT NULL,
        PrescriptionID INT NULL,
        Status NVARCHAR(20) NOT NULL
            CONSTRAINT DF_Order_Status DEFAULT (N'Placed'),
        TotalAmount DECIMAL(10,2) NOT NULL,

        CONSTRAINT FK_Order_Customer
            FOREIGN KEY (CustomerID)
            REFERENCES dbo.Customer(CustomerID),

        CONSTRAINT FK_Order_Prescription
            FOREIGN KEY (PrescriptionID)
            REFERENCES dbo.Prescription(PrescriptionID)
    );
END
GO

IF OBJECT_ID(N'dbo.OrderItem', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderItem
    (
        OrderItemID INT IDENTITY(1,1) PRIMARY KEY,
        OrderID INT NOT NULL,
        MedicineID INT NOT NULL,
        Quantity INT NOT NULL CONSTRAINT CK_OrderItem_Quantity CHECK (Quantity > 0),
        CONSTRAINT FK_OrderItem_Order FOREIGN KEY (OrderID) REFERENCES dbo.[Order](OrderID),
        CONSTRAINT FK_OrderItem_Medicine FOREIGN KEY (MedicineID) REFERENCES dbo.Medicine(MedicineID)
    );
END
GO

-- Verify all six tables

SELECT TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
  AND TABLE_SCHEMA = 'dbo'
ORDER BY TABLE_NAME;
GO

-- QUESTION 3: Insert sample data into all six tables
-- Minimum 10 records in each table and 200 Stock records

-- 3.1 Insert 10 customers

IF NOT EXISTS (SELECT 1 FROM dbo.Customer)
BEGIN
    INSERT INTO dbo.Customer
        (FirstName, LastName, Email, Address)
    VALUES
    (N'Arun', N'Kumar', N'arun@gmail.com', N'Coimbatore'),
    (N'Priya', N'Sharma', N'priya@gmail.com', N'Chennai'),
    (N'Rahul', N'Raj', N'rahul@gmail.com', N'Pollachi'),
    (N'Divya', N'Suresh', N'divya@gmail.com', N'Salem'),
    (N'Karthik', N'Raja', N'karthik@gmail.com', N'Erode'),
    (N'Meena', N'Devi', N'meena@gmail.com', N'Madurai'),
    (N'Vijay', N'Kumar', N'vijay@gmail.com', N'Trichy'),
    (N'Anitha', N'Ravi', N'anitha@gmail.com', N'Tiruppur'),
    (N'Sanjay', N'Kumar', N'sanjay@gmail.com', N'Karur'),
    (N'Kavya', N'Mohan', N'kavya@gmail.com', N'Chennai');
END
GO

-- 3.2 Insert 10 warehouses

IF NOT EXISTS (SELECT 1 FROM dbo.Warehous)
BEGIN
    INSERT INTO dbo.Warehous
        (WarehouseName, City)
    VALUES
    (N'Central Warehouse', N'Coimbatore'),
    (N'North Warehouse', N'Chennai'),
    (N'South Warehouse', N'Madurai'),
    (N'East Warehouse', N'Salem'),
    (N'West Warehouse', N'Erode'),
    (N'City Warehouse', N'Trichy'),
    (N'Main Warehouse', N'Tiruppur'),
    (N'Medical Warehouse', N'Karur'),
    (N'Storage Warehouse', N'Pollachi'),
    (N'Regional Warehouse', N'Chennai');
END
GO

-- 3.3 Insert 10 medicines

IF NOT EXISTS (SELECT 1 FROM dbo.Medicine)
BEGIN
    INSERT INTO dbo.Medicine
        (Name, RequiresPrescription, Price, ExpiryDate, WarehouseID)
    VALUES
    (N'Paracetamol', 0, 25.00, '2028-12-31', 1),
    (N'Amoxicillin', 1, 85.00, '2028-10-31', 2),
    (N'Cetirizine', 0, 35.00, '2029-06-30', 3),
    (N'Azithromycin', 1, 120.00, '2028-08-31', 4),
    (N'Vitamin C', 0, 60.00, '2029-12-31', 5),
    (N'Metformin', 1, 45.00, '2028-11-30', 6),
    (N'Ibuprofen', 0, 40.00, '2029-03-31', 7),
    (N'Omeprazole', 1, 75.00, '2028-09-30', 8),
    (N'Cough Syrup', 0, 95.00, '2029-05-31', 9),
    (N'Calcium Tablets', 0, 110.00, '2029-10-31', 10);
END
GO

-- 3.4 Insert 200 stock records

IF NOT EXISTS (SELECT 1 FROM dbo.Stock)
BEGIN
    ;WITH Numbers AS
    (
        SELECT TOP (200)
            ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
        FROM sys.all_objects AS a
        CROSS JOIN sys.all_objects AS b
    )
    INSERT INTO dbo.Stock
        (MedicineID, WarehouseID, QuantityAvailable)
    SELECT
        ((n - 1) % 10) + 1,
        ((n - 1) % 10) + 1,
        10 + n
    FROM Numbers;
END
GO

-- 3.5 Insert 10 prescriptions

IF NOT EXISTS (SELECT 1 FROM dbo.Prescription)
BEGIN
    INSERT INTO dbo.Prescription
        (CustomerID, DocumentPath, VerifiedBy, VerifiedOn, Status)
    VALUES
    (1, N'Documents/Prescription1.pdf', 101, '2026-01-10', N'Approved'),
    (2, N'Documents/Prescription2.pdf', 102, '2026-01-11', N'Approved'),
    (3, N'Documents/Prescription3.pdf', 103, '2026-01-12', N'Pending'),
    (4, N'Documents/Prescription4.pdf', 104, '2026-01-13', N'Approved'),
    (5, N'Documents/Prescription5.pdf', 105, '2026-01-14', N'Pending'),
    (6, N'Documents/Prescription6.pdf', 106, '2026-01-15', N'Approved'),
    (7, N'Documents/Prescription7.pdf', 107, '2026-01-16', N'Pending'),
    (8, N'Documents/Prescription8.pdf', 108, '2026-01-17', N'Approved'),
    (9, N'Documents/Prescription9.pdf', 109, '2026-01-18', N'Pending'),
    (10, N'Documents/Prescription10.pdf', 110, '2026-01-19', N'Approved');
END
GO

-- 3.6 Insert 10 orders

IF NOT EXISTS (SELECT 1 FROM dbo.[Order])
BEGIN
    INSERT INTO dbo.[Order]
        (CustomerID, OrderDate, PrescriptionID, Status, TotalAmount)
    VALUES
    (1, '2026-02-01', 1, N'Placed', 250.00),
    (2, '2026-02-02', 2, N'Delivered', 450.00),
    (3, '2026-02-03', 3, N'Placed', 150.00),
    (4, '2026-02-04', 4, N'Shipped', 320.00),
    (5, '2026-02-05', 5, N'Placed', 500.00),
    (6, '2026-02-06', 6, N'Delivered', 180.00),
    (7, '2026-02-07', 7, N'Placed', 275.00),
    (8, '2026-02-08', 8, N'Shipped', 390.00),
    (9, '2026-02-09', 9, N'Placed', 125.00),
    (10, '2026-02-10', 10, N'Delivered', 600.00);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.OrderItem)
BEGIN
    ;WITH SampleItems AS
    (
        SELECT *
        FROM (VALUES
            (1, 1, 2), (2, 2, 1), (3, 3, 3), (4, 4, 1), (5, 5, 2),
            (6, 6, 1), (7, 7, 4), (8, 8, 1), (9, 9, 2), (10, 10, 1)
        ) AS sample(CustomerID, MedicineID, Quantity)
    )
    INSERT INTO dbo.OrderItem (OrderID, MedicineID, Quantity)
    SELECT orders.OrderID, samples.MedicineID, samples.Quantity
    FROM SampleItems AS samples
    CROSS APPLY
    (
        SELECT TOP (1) OrderID
        FROM dbo.[Order]
        WHERE CustomerID = samples.CustomerID
        ORDER BY OrderID
    ) AS orders
    WHERE EXISTS
    (
        SELECT 1
        FROM dbo.Medicine
        WHERE MedicineID = samples.MedicineID
    );
END
GO

PRINT 'Sample data insertion completed.';
GO

-- Verify inserted record counts

SELECT 'Customer' AS TableName, COUNT(*) AS TotalRecords
FROM dbo.Customer

UNION ALL

SELECT 'Medicine', COUNT(*) FROM dbo.Medicine

UNION ALL

SELECT 'Warehous', COUNT(*) FROM dbo.Warehous

UNION ALL

SELECT 'Stock', COUNT(*) FROM dbo.Stock

UNION ALL

SELECT 'Prescription', COUNT(*) FROM dbo.Prescription

UNION ALL

SELECT 'Order', COUNT(*) FROM dbo.[Order];
GO

-- QUESTION 4: Test PRIMARY KEY, UNIQUE, CHECK,
-- FOREIGN KEY and DEFAULT constraints

BEGIN TRANSACTION;

-- 4.1 PRIMARY KEY TEST

PRINT '4.1 PRIMARY KEY TEST';

BEGIN TRY
    SET IDENTITY_INSERT dbo.Customer ON;

    INSERT INTO dbo.Customer
        (CustomerID, FirstName, LastName, Email, Address)
    VALUES
        (1, N'Test', N'User', N'pk_test@gmail.com', N'Chennai');

    PRINT 'FAILED: Duplicate primary key was accepted.';
END TRY
BEGIN CATCH
    PRINT 'PASSED: Duplicate primary key was rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;

BEGIN TRY
    SET IDENTITY_INSERT dbo.Customer OFF;
END TRY
BEGIN CATCH
    PRINT ERROR_MESSAGE();
END CATCH;

-- 4.2 UNIQUE CONSTRAINT TEST

PRINT '4.2 UNIQUE CONSTRAINT TEST';

BEGIN TRY
    INSERT INTO dbo.Customer
        (FirstName, LastName, Email, Address)
    VALUES
        (N'Test', N'Unique', N'unique_test@gmail.com', N'Coimbatore');

    PRINT 'PASSED: New unique email was accepted.';
END TRY
BEGIN CATCH
    PRINT ERROR_MESSAGE();
END CATCH;

BEGIN TRY
    INSERT INTO dbo.Customer
        (FirstName, LastName, Email, Address)
    VALUES
        (N'Duplicate', N'User', N'arun@gmail.com', N'Chennai');

    PRINT 'FAILED: Duplicate email was accepted.';
END TRY
BEGIN CATCH
    PRINT 'PASSED: Duplicate email was rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;

-- 4.3 CHECK CONSTRAINT TEST

PRINT '4.3 CHECK CONSTRAINT TEST';

BEGIN TRY
    INSERT INTO dbo.Medicine
        (Name, RequiresPrescription, Price, ExpiryDate, WarehouseID)
    VALUES
        (N'Invalid Medicine', 0, -50.00, '2029-12-31', 1);

    PRINT 'FAILED: Negative medicine price was accepted.';
END TRY
BEGIN CATCH
    PRINT 'PASSED: Negative medicine price was rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;

BEGIN TRY
    INSERT INTO dbo.Stock
        (MedicineID, WarehouseID, QuantityAvailable)
    VALUES
        (1, 1, -10);

    PRINT 'FAILED: Negative stock quantity was accepted.';
END TRY
BEGIN CATCH
    PRINT 'PASSED: Negative stock quantity was rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;

-- 4.4 FOREIGN KEY CONSTRAINT TEST

PRINT '4.4 FOREIGN KEY CONSTRAINT TEST';

BEGIN TRY
    INSERT INTO dbo.Stock
        (MedicineID, WarehouseID, QuantityAvailable)
    VALUES
        (9999, 1, 20);

    PRINT 'FAILED: Invalid MedicineID was accepted.';
END TRY
BEGIN CATCH
    PRINT 'PASSED: Invalid MedicineID was rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;

BEGIN TRY
    INSERT INTO dbo.Stock
        (MedicineID, WarehouseID, QuantityAvailable)
    VALUES
        (1, 9999, 20);

    PRINT 'FAILED: Invalid WarehouseID was accepted.';
END TRY
BEGIN CATCH
    PRINT 'PASSED: Invalid WarehouseID was rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;

BEGIN TRY
    INSERT INTO dbo.Prescription
        (CustomerID, DocumentPath, Status)
    VALUES
        (9999, N'Test/invalid.pdf', N'Pending');

    PRINT 'FAILED: Invalid Prescription CustomerID was accepted.';
END TRY
BEGIN CATCH
    PRINT 'PASSED: Invalid Prescription CustomerID was rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;

BEGIN TRY
    INSERT INTO dbo.[Order]
        (CustomerID, OrderDate, PrescriptionID, Status, TotalAmount)
    VALUES
        (9999, SYSDATETIME(), 1, N'Placed', 200.00);

    PRINT 'FAILED: Invalid Order CustomerID was accepted.';
END TRY
BEGIN CATCH
    PRINT 'PASSED: Invalid Order CustomerID was rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;

BEGIN TRY
    INSERT INTO dbo.[Order]
        (CustomerID, OrderDate, PrescriptionID, Status, TotalAmount)
    VALUES
        (1, SYSDATETIME(), 9999, N'Placed', 200.00);

    PRINT 'FAILED: Invalid Order PrescriptionID was accepted.';
END TRY
BEGIN CATCH
    PRINT 'PASSED: Invalid Order PrescriptionID was rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;

-- 4.5 DEFAULT CONSTRAINT TEST

PRINT '4.5 DEFAULT CONSTRAINT TEST';

INSERT INTO dbo.Medicine
    (Name, Price, ExpiryDate, WarehouseID)
VALUES
    (N'Default Test Medicine', 60.00, '2029-12-31', 1);

SELECT Name, RequiresPrescription
FROM dbo.Medicine
WHERE Name = N'Default Test Medicine';

INSERT INTO dbo.Prescription
    (CustomerID, DocumentPath)
VALUES
    (1, N'Test/default.pdf');

SELECT PrescriptionID, Status
FROM dbo.Prescription
WHERE DocumentPath = N'Test/default.pdf';

INSERT INTO dbo.[Order]
    (CustomerID, OrderDate, PrescriptionID, TotalAmount)
VALUES
    (1, SYSDATETIME(), 1, 100.00);

SELECT TOP (1) OrderID, Status
FROM dbo.[Order]
WHERE TotalAmount = 100.00
ORDER BY OrderID DESC;

-- Rollback test records

ROLLBACK TRANSACTION;

PRINT 'Constraint test records rolled back.';
GO

-- QUESTION 5: Perform final database verification


-- 5.1 Verify record counts

PRINT '5.1 TABLE RECORD COUNT VERIFICATION';

SELECT 'Customer' AS TableName, COUNT(*) AS TotalRecords
FROM dbo.Customer

UNION ALL

SELECT 'Medicine', COUNT(*) FROM dbo.Medicine

UNION ALL

SELECT 'Warehous', COUNT(*) FROM dbo.Warehous

UNION ALL

SELECT 'Stock', COUNT(*) FROM dbo.Stock

UNION ALL

SELECT 'Prescription', COUNT(*) FROM dbo.Prescription

UNION ALL

SELECT 'Order', COUNT(*) FROM dbo.[Order];
GO

-- 5.2 Verify primary keys

PRINT '5.2 PRIMARY KEY VERIFICATION';

SELECT TABLE_NAME, CONSTRAINT_NAME
FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
WHERE CONSTRAINT_TYPE = 'PRIMARY KEY'
ORDER BY TABLE_NAME;
GO

-- 5.3 Verify foreign keys

PRINT '5.3 FOREIGN KEY VERIFICATION';

SELECT
    OBJECT_NAME(parent_object_id) AS TableName,
    name AS ForeignKeyName
FROM sys.foreign_keys
ORDER BY TableName;
GO

-- 5.4 Verify unique constraints

PRINT '5.4 UNIQUE CONSTRAINT VERIFICATION';

SELECT TABLE_NAME, CONSTRAINT_NAME
FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
WHERE CONSTRAINT_TYPE = 'UNIQUE'
ORDER BY TABLE_NAME;
GO

-- 5.5 Verify check constraints

PRINT '5.5 CHECK CONSTRAINT VERIFICATION';

SELECT
    OBJECT_NAME(parent_object_id) AS TableName,
    name AS CheckConstraintName
FROM sys.check_constraints
ORDER BY TableName;
GO

-- 5.6 Verify default constraints

PRINT '5.6 DEFAULT CONSTRAINT VERIFICATION';

SELECT
    OBJECT_NAME(parent_object_id) AS TableName,
    name AS DefaultConstraintName
FROM sys.default_constraints
ORDER BY TableName;
GO

-- 5.7 Verify all six tables exist

PRINT '5.7 TABLE EXISTENCE VERIFICATION';

SELECT
    TABLE_NAME,
    'Table Exists' AS VerificationStatus
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
  AND TABLE_SCHEMA = 'dbo'
ORDER BY TABLE_NAME;
GO


-- QUESTION 6: Validate foreign key data consistency
-- All relationships should return zero invalid records

PRINT '6. FOREIGN KEY DATA CONSISTENCY';

SELECT
    'Stock - Medicine' AS Relationship,
    COUNT(*) AS InvalidRecords
FROM dbo.Stock AS s
LEFT JOIN dbo.Medicine AS m
    ON s.MedicineID = m.MedicineID
WHERE m.MedicineID IS NULL

UNION ALL

SELECT
    'Stock - Warehous',
    COUNT(*)
FROM dbo.Stock AS s
LEFT JOIN dbo.Warehous AS w
    ON s.WarehouseID = w.WarehouseID
WHERE w.WarehouseID IS NULL

UNION ALL

SELECT
    'Prescription - Customer',
    COUNT(*)
FROM dbo.Prescription AS p
LEFT JOIN dbo.Customer AS c
    ON p.CustomerID = c.CustomerID
WHERE c.CustomerID IS NULL

UNION ALL

SELECT
    'Order - Customer',
    COUNT(*)
FROM dbo.[Order] AS o
LEFT JOIN dbo.Customer AS c
    ON o.CustomerID = c.CustomerID
WHERE c.CustomerID IS NULL

UNION ALL

SELECT
    'Order - Prescription',
    COUNT(*)
FROM dbo.[Order] AS o
LEFT JOIN dbo.Prescription AS p
    ON o.PrescriptionID = p.PrescriptionID
WHERE o.PrescriptionID IS NOT NULL
  AND p.PrescriptionID IS NULL;
GO

PRINT 'MediCartDB complete verification finished.';
GO