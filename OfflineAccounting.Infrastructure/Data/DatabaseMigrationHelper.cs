using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace OfflineAccounting.Infrastructure.Data
{
    public static class DatabaseMigrationHelper
    {
        public static void ApplyMigrations(string connectionString = "Data Source=OfflineAccounting.db")
        {
            using var connection = new SqliteConnection(connectionString);
            connection.Open();

            // Check if core tables exist before trying to add columns
            // If the database is brand new, EnsureCreated() in OnStartup will handle initial creation
            if (!TableExists(connection, "Parties"))
            {
                connection.Close();
                return; // Skip migrations - EnsureCreated will create tables with all columns
            }

            // Add missing columns to Companies table
            TryAddColumn(connection, "Companies", "InvoiceSize", "TEXT DEFAULT 'A4'");
            TryAddColumn(connection, "Companies", "BackupFrequency", "TEXT DEFAULT 'Weekly'");
            TryAddColumn(connection, "Companies", "BackupPath", "TEXT");
            TryAddColumn(connection, "Companies", "LastBackupDate", "TEXT");
            TryAddColumn(connection, "Companies", "BackupRetainVersions", "INTEGER DEFAULT 5");
            TryAddColumn(connection, "Companies", "AutoBackupEnabled", "INTEGER DEFAULT 0");
            TryAddColumn(connection, "Companies", "ExpenseCategoriesSeeded", "INTEGER DEFAULT 0");

            // Add CategoryId to Expenses table
            TryAddColumn(connection, "Expenses", "CategoryId", "INTEGER");

            // Add new Invoice columns
            TryAddColumn(connection, "Invoices", "Notes", "TEXT");
            TryAddColumn(connection, "Invoices", "ReferenceNumber", "TEXT");

            // Add new InvoiceItem columns
            TryAddColumn(connection, "InvoiceItems", "Description", "TEXT");
            TryAddColumn(connection, "InvoiceItems", "HSNCode", "TEXT");
            TryAddColumn(connection, "InvoiceItems", "Discount", "REAL DEFAULT 0");

            // Add UPI field to Parties
            TryAddColumn(connection, "Parties", "UpiId", "TEXT");

            // Add new Staff columns
            TryAddColumn(connection, "Staff", "DocumentPaths", "TEXT");

            // Add PurchaseId to Payments
            TryAddColumn(connection, "Payments", "PurchaseId", "INTEGER");

            // Create Staff table if not exists
            ExecuteNonQuery(connection, @"
                CREATE TABLE IF NOT EXISTS Staff (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Phone TEXT,
                    Email TEXT,
                    Address TEXT,
                    Role TEXT,
                    JoiningDate TEXT,
                    Salary REAL DEFAULT 0,
                    PhotoPath TEXT,
                    IsActive INTEGER DEFAULT 1,
                    UserId INTEGER,
                    CompanyId INTEGER NOT NULL,
                    FOREIGN KEY (CompanyId) REFERENCES Companies(Id)
                )");

            // Create Attendances table if not exists
            ExecuteNonQuery(connection, @"
                CREATE TABLE IF NOT EXISTS Attendances (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    StaffId INTEGER NOT NULL,
                    Date TEXT NOT NULL,
                    CheckIn TEXT,
                    CheckOut TEXT,
                    Status TEXT DEFAULT 'Present',
                    Notes TEXT,
                    CompanyId INTEGER NOT NULL,
                    FOREIGN KEY (StaffId) REFERENCES Staff(Id),
                    FOREIGN KEY (CompanyId) REFERENCES Companies(Id)
                )");

            // Create ExpenseCategories table if not exists
            ExecuteNonQuery(connection, @"
                CREATE TABLE IF NOT EXISTS ExpenseCategories (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Icon TEXT,
                    Color TEXT,
                    Description TEXT,
                    IsDefault INTEGER DEFAULT 0,
                    IsActive INTEGER DEFAULT 1,
                    CompanyId INTEGER NOT NULL,
                    FOREIGN KEY (CompanyId) REFERENCES Companies(Id)
                )");

            // Create RecurringExpenses table if not exists
            ExecuteNonQuery(connection, @"
                CREATE TABLE IF NOT EXISTS RecurringExpenses (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Amount REAL NOT NULL,
                    Description TEXT,
                    CategoryId INTEGER,
                    LedgerId INTEGER,
                    Mode TEXT DEFAULT 'Cash',
                    Frequency TEXT DEFAULT 'Monthly',
                    StartDate TEXT,
                    EndDate TEXT,
                    NextDueDate TEXT,
                    LastGeneratedDate TEXT,
                    IsActive INTEGER DEFAULT 1,
                    AutoCreate INTEGER DEFAULT 0,
                    CompanyId INTEGER NOT NULL,
                    FOREIGN KEY (CategoryId) REFERENCES ExpenseCategories(Id),
                    FOREIGN KEY (LedgerId) REFERENCES Ledgers(Id),
                    FOREIGN KEY (CompanyId) REFERENCES Companies(Id)
                )");

            // Create InvoiceEditHistories table if not exists
            ExecuteNonQuery(connection, @"
                CREATE TABLE IF NOT EXISTS InvoiceEditHistories (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    InvoiceId INTEGER NOT NULL,
                    FieldName TEXT NOT NULL,
                    OldValue TEXT,
                    NewValue TEXT,
                    EditedAt TEXT NOT NULL,
                    EditedBy TEXT,
                    CompanyId INTEGER NOT NULL,
                    FOREIGN KEY (InvoiceId) REFERENCES Invoices(Id),
                    FOREIGN KEY (CompanyId) REFERENCES Companies(Id)
                )");

            connection.Close();
        }

        private static void TryAddColumn(SqliteConnection connection, string table, string column, string definition)
        {
            try
            {
                ExecuteNonQuery(connection, $"ALTER TABLE {table} ADD COLUMN {column} {definition}");
            }
            catch (SqliteException)
            {
                // Column already exists, ignore
            }
        }

        private static void ExecuteNonQuery(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        private static bool TableExists(SqliteConnection connection, string tableName)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='{tableName}'";
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        }
    }
}
