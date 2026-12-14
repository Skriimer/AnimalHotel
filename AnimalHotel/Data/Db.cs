using System.Data;
using Microsoft.Data.SqlClient;

namespace AnimalHotel.Data;

public static class Db
{
    public static SqlConnection CreateConnection()
    {
        return new SqlConnection(ConfigService.GetConnectionString());
    }

    public static void Initialize()
    {
        var builder = ConfigService.GetBuilder();
        if (string.IsNullOrWhiteSpace(builder.InitialCatalog))
            throw new InvalidOperationException("В строке подключения не указана база данных.");

        var databaseName = builder.InitialCatalog;

        var masterBuilder = new SqlConnectionStringBuilder(builder.ConnectionString)
        {
            InitialCatalog = "master"
        };

        using (var master = new SqlConnection(masterBuilder.ConnectionString))
        {
            master.Open();

            using (var check = new SqlCommand("SELECT DB_ID(@name)", master))
            {
                check.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = databaseName;
                var exists = check.ExecuteScalar();
                if (exists == null || exists == DBNull.Value)
                {
                    using var create = new SqlCommand(
                        "CREATE DATABASE " + QuoteIdentifier(databaseName), master)
                    {
                        CommandTimeout = 120
                    };
                    create.ExecuteNonQuery();
                }
            }
        }

        using var connection = new SqlConnection(builder.ConnectionString);
        connection.Open();
        EnsureSchema(connection);
    }

    public static (bool Success, string Message) TestConnection(string server, string database, string login,
        string password, bool trustCertificate = true)
    {
        try
        {
            var builder = ConfigService.BuildTemporary(server, database, login, password, trustCertificate);
            using var connection = new SqlConnection(builder.ConnectionString);
            connection.Open();
            using var command = new SqlCommand("SELECT 1", connection);
            command.ExecuteScalar();
            return (true, "Подключение к указанной базе данных выполнено успешно.");
        }
        catch (Exception ex)
        {
            try
            {
                var masterBuilder = ConfigService.BuildTemporary(server, "master", login, password, trustCertificate);
                using var connection = new SqlConnection(masterBuilder.ConnectionString);
                connection.Open();
                using var command = new SqlCommand("SELECT 1", connection);
                command.ExecuteScalar();
                return (true,
                    "Сервер доступен. Указанная база данных пока не существует — она будет создана при запуске.\n\n" +
                    "Причина проверки через master: " + ex.Message);
            }
            catch (Exception masterEx)
            {
                return (false, "Не удалось подключиться к SQL Server.\n\n" + masterEx.Message);
            }
        }
    }

    public static string QuoteIdentifier(string value)
    {
        return "[" + (value ?? string.Empty).Replace("]", "]]") + "]";
    }

    private static void EnsureSchema(SqlConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        try
        {
            using (var command = new SqlCommand(SchemaSql, connection, transaction))
            {
                command.CommandTimeout = 120;
                command.ExecuteNonQuery();
            }

            SeedAdministrator(connection, transaction);
            transaction.Commit();
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    private static void SeedAdministrator(SqlConnection connection, SqlTransaction transaction)
    {
        using (var check = new SqlCommand(
                   "SELECT COUNT(1) FROM dbo.Users WHERE Login = @login", connection, transaction))
        {
            check.Parameters.Add("@login", SqlDbType.NVarChar, 100).Value = "admin";
            if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                return;
        }

        var salt = PasswordHasher.CreateSalt();
        var hash = PasswordHasher.HashPassword("admin", salt);

        using var insert = new SqlCommand(@"
INSERT INTO dbo.Users (Login, PasswordHash, Salt, Role, MustChangePassword)
VALUES (@login, @hash, @salt, N'Admin', 1);", connection, transaction);
        insert.Parameters.Add("@login", SqlDbType.NVarChar, 100).Value = "admin";
        insert.Parameters.Add("@hash", SqlDbType.NVarChar, 200).Value = hash;
        insert.Parameters.Add("@salt", SqlDbType.NVarChar, 100).Value = salt;
        insert.ExecuteNonQuery();
    }

    private const string SchemaSql = @"
IF OBJECT_ID(N'dbo.Clients', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Clients
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clients PRIMARY KEY,
        FullName        NVARCHAR(200) NOT NULL,
        Phone           NVARCHAR(50) NOT NULL,
        Email           NVARCHAR(200) NULL,
        Address         NVARCHAR(300) NULL,
        AnimalName      NVARCHAR(100) NOT NULL,
        Species         NVARCHAR(100) NOT NULL,
        Breed           NVARCHAR(100) NULL,
        AgeOrBirthDate  NVARCHAR(100) NULL,
        Notes           NVARCHAR(1000) NULL,
        IsDeleted       BIT NOT NULL CONSTRAINT DF_Clients_IsDeleted DEFAULT(0),
        CONSTRAINT CK_Clients_FullName CHECK (LEN(LTRIM(RTRIM(FullName))) > 0),
        CONSTRAINT CK_Clients_Phone CHECK (LEN(LTRIM(RTRIM(Phone))) > 0),
        CONSTRAINT CK_Clients_AnimalName CHECK (LEN(LTRIM(RTRIM(AnimalName))) > 0),
        CONSTRAINT CK_Clients_Species CHECK (LEN(LTRIM(RTRIM(Species))) > 0)
    );
END;

IF OBJECT_ID(N'dbo.Rooms', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Rooms
    (
        Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Rooms PRIMARY KEY,
        Name         NVARCHAR(100) NOT NULL CONSTRAINT UQ_Rooms_Name UNIQUE,
        PricePerDay  DECIMAL(10,2) NOT NULL,
        IsDeleted    BIT NOT NULL CONSTRAINT DF_Rooms_IsDeleted DEFAULT(0),
        CONSTRAINT CK_Rooms_Name CHECK (LEN(LTRIM(RTRIM(Name))) > 0),
        CONSTRAINT CK_Rooms_Price CHECK (PricePerDay > 0)
    );
END;

IF OBJECT_ID(N'dbo.Placements', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Placements
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Placements PRIMARY KEY,
        ClientId        INT NOT NULL,
        RoomId          INT NOT NULL,
        PlannedCheckIn  DATE NOT NULL,
        PlannedCheckOut DATE NOT NULL,
        ActualCheckIn   DATETIME NULL,
        ActualCheckOut  DATETIME NULL,
        PricePerDay     DECIMAL(10,2) NOT NULL,
        TotalAmount     DECIMAL(12,2) NULL,
        Status          NVARCHAR(20) NOT NULL,
        IsPaid          BIT NOT NULL CONSTRAINT DF_Placements_IsPaid DEFAULT(0),
        PaidDate        DATE NULL,
        CONSTRAINT FK_Placements_Clients FOREIGN KEY (ClientId) REFERENCES dbo.Clients(Id),
        CONSTRAINT FK_Placements_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(Id),
        CONSTRAINT CK_Placements_PlannedDates CHECK (PlannedCheckOut > PlannedCheckIn),
        CONSTRAINT CK_Placements_ActualDates CHECK (ActualCheckOut IS NULL OR (ActualCheckIn IS NOT NULL AND ActualCheckOut > ActualCheckIn)),
        CONSTRAINT CK_Placements_Price CHECK (PricePerDay > 0),
        CONSTRAINT CK_Placements_Total CHECK (TotalAmount IS NULL OR TotalAmount >= 0),
        CONSTRAINT CK_Placements_Status CHECK (Status IN (N'Оформлен', N'Заселён', N'Завершено', N'Отменено')),
        CONSTRAINT CK_Placements_Payment CHECK ((IsPaid = 0 AND PaidDate IS NULL) OR (IsPaid = 1 AND PaidDate IS NOT NULL)),
        CONSTRAINT CK_Placements_StatusDates CHECK
        (
            (Status = N'Оформлен' AND ActualCheckIn IS NULL AND ActualCheckOut IS NULL) OR
            (Status = N'Заселён' AND ActualCheckIn IS NOT NULL AND ActualCheckOut IS NULL) OR
            (Status = N'Завершено' AND ActualCheckIn IS NOT NULL AND ActualCheckOut IS NOT NULL AND TotalAmount IS NOT NULL) OR
            (Status = N'Отменено')
        )
    );
END;

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id                   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Login                NVARCHAR(100) NOT NULL CONSTRAINT UQ_Users_Login UNIQUE,
        PasswordHash         NVARCHAR(200) NOT NULL,
        Salt                 NVARCHAR(100) NOT NULL,
        Role                 NVARCHAR(20) NOT NULL,
        MustChangePassword   BIT NOT NULL CONSTRAINT DF_Users_MustChange DEFAULT(0),
        CONSTRAINT CK_Users_Login CHECK (LEN(LTRIM(RTRIM(Login))) > 0),
        CONSTRAINT CK_Users_Role CHECK (Role IN (N'Admin', N'Employee'))
    );
END;

IF OBJECT_ID(N'dbo.ActionLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ActionLog
    (
        Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ActionLog PRIMARY KEY,
        UserId       INT NOT NULL,
        [Timestamp]  DATETIME NOT NULL CONSTRAINT DF_ActionLog_Timestamp DEFAULT(GETDATE()),
        ActionType   NVARCHAR(100) NOT NULL,
        Entity       NVARCHAR(100) NULL,
        Description  NVARCHAR(2000) NULL,
        CONSTRAINT FK_ActionLog_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Placements_Client' AND object_id = OBJECT_ID(N'dbo.Placements'))
    CREATE INDEX IX_Placements_Client ON dbo.Placements(ClientId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Placements_Room' AND object_id = OBJECT_ID(N'dbo.Placements'))
    CREATE INDEX IX_Placements_Room ON dbo.Placements(RoomId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Placements_Status' AND object_id = OBJECT_ID(N'dbo.Placements'))
    CREATE INDEX IX_Placements_Status ON dbo.Placements(Status, PlannedCheckIn, PlannedCheckOut);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ActionLog_Timestamp' AND object_id = OBJECT_ID(N'dbo.ActionLog'))
    CREATE INDEX IX_ActionLog_Timestamp ON dbo.ActionLog([Timestamp] DESC);

IF OBJECT_ID(N'dbo.TR_Placements_OneActiveClient', N'TR') IS NULL
EXEC(N'
CREATE TRIGGER dbo.TR_Placements_OneActiveClient
ON dbo.Placements
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS
    (
        SELECT 1
        FROM dbo.Placements p
        INNER JOIN inserted i ON i.ClientId = p.ClientId
        WHERE p.Status IN (N''Оформлен'', N''Заселён'')
          AND i.Status IN (N''Оформлен'', N''Заселён'')
        GROUP BY p.ClientId
        HAVING COUNT(*) > 1
    )
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 51001, N''У клиента уже есть активное размещение (Оформлен или Заселён).'', 1;
    END;
END;
');

IF OBJECT_ID(N'dbo.TR_Placements_NoRoomOverlap', N'TR') IS NULL
EXEC(N'
CREATE TRIGGER dbo.TR_Placements_NoRoomOverlap
ON dbo.Placements
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS
    (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Placements p ON p.RoomId = i.RoomId AND p.Id <> i.Id
        WHERE i.Status IN (N''Оформлен'', N''Заселён'')
          AND p.Status IN (N''Оформлен'', N''Заселён'')
          AND p.PlannedCheckIn < i.PlannedCheckOut
          AND p.PlannedCheckOut > i.PlannedCheckIn
    )
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 51002, N''Период размещения пересекается с другим размещением в этом номере.'', 1;
    END;
END;
');

IF OBJECT_ID(N'dbo.TR_Clients_PreventDeleteActive', N'TR') IS NULL
EXEC(N'
CREATE TRIGGER dbo.TR_Clients_PreventDeleteActive
ON dbo.Clients
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS
    (
        SELECT 1
        FROM inserted i
        WHERE i.IsDeleted = 1
          AND EXISTS
          (
              SELECT 1 FROM dbo.Placements p
              WHERE p.ClientId = i.Id
                AND p.Status IN (N''Оформлен'', N''Заселён'')
          )
    )
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 51003, N''Нельзя удалить клиента, у которого есть активное размещение.'', 1;
    END;
END;
');

IF OBJECT_ID(N'dbo.TR_Rooms_PreventDeleteActive', N'TR') IS NULL
EXEC(N'
CREATE TRIGGER dbo.TR_Rooms_PreventDeleteActive
ON dbo.Rooms
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS
    (
        SELECT 1
        FROM inserted i
        WHERE i.IsDeleted = 1
          AND EXISTS
          (
              SELECT 1 FROM dbo.Placements p
              WHERE p.RoomId = i.Id
                AND p.Status IN (N''Оформлен'', N''Заселён'')
          )
    )
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 51004, N''Нельзя удалить номер, у которого есть активное размещение.'', 1;
    END;
END;
');

IF OBJECT_ID(N'dbo.TR_Placements_NoDelete', N'TR') IS NULL
EXEC(N'
CREATE TRIGGER dbo.TR_Placements_NoDelete
ON dbo.Placements
INSTEAD OF DELETE
AS
BEGIN
    THROW 51005, N''Размещения нельзя удалять. Используйте отмену заезда.'', 1;
END;
');
";
}
