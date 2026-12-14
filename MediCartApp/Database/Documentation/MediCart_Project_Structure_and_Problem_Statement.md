# MediCart Project Report

## 1. Project Overview

MediCart is a .NET 10 console-based pharmacy management application backed by Microsoft SQL Server. It brings customer, medicine, warehouse, stock, prescription, and order operations into one system, with domain rules intended to prevent unsafe or invalid pharmacy transactions.

## 2. Problem Statement

Pharmacy operations involve more than recording a sale. Staff must maintain accurate medicine and customer records, track quantities across warehouses, monitor expiry dates, and ensure prescription-only medicines are approved for the correct customer before an order is shipped. When these tasks are handled separately or manually, inventory discrepancies, expired products, unauthorized prescription sales, and inconsistent order records can result.

MediCart addresses this problem by providing a single application and relational database for these workflows. It validates key operations in the application, uses database constraints and transactions to protect data, and provides reports to help identify stock and sales conditions that need attention.

## 3. Objectives and Functional Scope

The implementation provides:

- Customer and medicine create, read, update, and delete operations.
- Warehouse and stock management, including reserve, release, and restock operations.
- Expiry-date and non-negative price/quantity validation.
- Prescription submission and pharmacist approval or rejection.
- Order creation and checkout, including prescription checks and stock deduction.
- Reports for low stock, medicines nearing expiry, top-selling medicines, pending prescriptions, monthly revenue by warehouse, and frequent customers.
- A concurrency operations demonstration.

## 4. Project Structure

```text
MediCartApp.slnx                  Solution containing the application and test projects
MediCartApp/
  Main/                            Console entry point, menus, and user interaction
  Entity/                          Domain models and business rules
  Service/                         Application workflows and business operations
  Dao/                             Database context and order repository/data access
  Util/                            SQL connection and configuration helpers
  Exceptions/                      Domain-specific exception types
  Database/
	SQL/                           SQL Server schema and sample-data script
	Documentation/                 Existing sprint documents and this report
	ScreenShots/                   Database verification and ER-diagram images
  appsettings.json                 Database configuration
  MediCartApp.csproj               Application project and package references
MediCartApp.Tests/
  UnitTest1.cs                     NUnit unit tests
  MediCartApp.Tests.csproj          Test project and test dependencies
```

### Main responsibilities

- **Main** — `MainModule` builds the service objects and presents the interactive console menus.
- **Entity** — Models concepts such as `Customer`, `Medicine`, `Order`, `Prescription`, `Stock`, and `Warehouse`. Domain methods enforce rules such as blocking expired medicine and requiring an approved customer prescription for prescription medicine.
- **Service** — Implements workflows for customers, medicines, orders, prescriptions, stock, warehouses, concurrency, and report generation. Interfaces define the service contracts.
- **Dao** — `DatabaseContext` supplies SQL Server commands and transactions. `IOrderRepository` and `SqlOrderRepository` separate order persistence from order validation/workflow logic.
- **Util** — `DBConnection` manages the SQL connection; `PropertyUtil` supplies configuration-derived connection settings.
- **Exceptions** — Named exceptions represent conditions such as insufficient stock, expired medicine, missing orders, invalid medicine data, prescription requirements, and warehouse capacity violations.
- **Database** — The SQL script creates the database objects and sample data; the documentation and screenshots record database work.
- **Tests** — NUnit tests exercise domain rules, reporting behavior, and selected service behavior without requiring a live database.

## 5. Application and Data Flow

A typical operation follows this path:

1. A user selects an action from the console menu.
2. `MainModule` calls the appropriate service.
3. The service validates the request and applies business rules using domain entities.
4. The service uses `DatabaseContext` (and, for order persistence, the repository) to execute parameterized SQL against SQL Server.
5. Results or domain-specific errors are returned to the console layer for display.

This separation keeps console interaction, business workflows, domain rules, and persistence responsibilities in distinct areas of the codebase.

## 6. Database Summary

The SQL Server script defines these core tables: `Customer`, `Warehous`, `Medicine`, `Stock`, `Prescription`, and `Order`. It also defines `OrderItem` to represent the medicines and quantities belonging to an order. Together, these are seven tables. Foreign keys connect orders and prescriptions to customers, stock to medicines and warehouses, and order items to orders and medicines. Check constraints protect values such as medicine price and available stock quantity.

The script also includes sample records and database verification queries. Review the script before running it in an environment that already contains a `MediCartDB` database.

## 7. Technology and Testing

- C# with the .NET 10 target framework.
- Microsoft SQL Server accessed through `Microsoft.Data.SqlClient`.
- JSON-based application configuration.
- NUnit test project with the Microsoft .NET test SDK and NUnit adapter.

The repository's test suite was run through `dotnet test`; all 34 tests passed in the verified run. The tests cover medicine pricing and expiry, prescription authorization and verification, stock and capacity rules, order behavior, and report filtering.

## 8. Debugger Exception Context

During the reported Visual Studio debugging session, the test assembly raised a `FileNotFoundException` for `System.Runtime, Version=10.0.0.0`. The .NET 10 runtime was present, and running the test project through `dotnet test` succeeded, so the error was not reproduced through the standard test runner. The available evidence points to a Visual Studio test-host/debug-launch mismatch or stale debug state, rather than a failure reproduced by the application tests.

To debug tests, use **Test Explorer → Debug** (or run them with `dotnet test`) rather than launching the test DLL as the application. If Visual Studio continues to fail, stop the existing debug session, clean and rebuild the solution, and then retry from Test Explorer.

## 9. Configuration and Execution Notes

Before running the application, configure the SQL Server instance and authentication settings for the local environment in `appsettings.json`, then execute the database script if the database has not already been set up. Avoid placing real passwords or other secrets in version-controlled configuration files. Run the tests from the solution/test project using Visual Studio Test Explorer or `dotnet test`.

## 10. Summary

MediCart is organized as a layered console application with explicit domain models, service workflows, SQL Server persistence, domain-specific errors, and NUnit tests. Its main purpose is to centralize pharmacy inventory and order handling while enforcing expiry, stock, and prescription safeguards. This report documents the current implementation; it does not change application behavior or source code.
