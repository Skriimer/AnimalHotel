using System.Data;
using AnimalHotel.Helpers;
using Microsoft.Data.SqlClient;

namespace AnimalHotel.Data;

public static class RoomRepository
{
    public static DataTable GetAll(string search = null, string status = "Все")
    {
        search = (search ?? string.Empty).Trim();
        status = string.IsNullOrWhiteSpace(status) ? "Все" : status;

        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT r.Id,
       r.Name AS [Номер],
       r.PricePerDay AS [Цена за сутки],
       CASE WHEN EXISTS
            (
                SELECT 1 FROM dbo.Placements p
                WHERE p.RoomId = r.Id
                  AND p.Status = N'Заселён'
                  AND p.ActualCheckOut IS NULL
            )
            THEN N'Занят' ELSE N'Свободен' END AS [Статус]
FROM dbo.Rooms r
WHERE r.IsDeleted = 0
  AND (@search = N'' OR r.Name LIKE @pattern)
  AND
  (
      @status = N'Все'
      OR (@status = N'Занят' AND EXISTS
          (
              SELECT 1 FROM dbo.Placements p
              WHERE p.RoomId = r.Id AND p.Status = N'Заселён' AND p.ActualCheckOut IS NULL
          ))
      OR (@status = N'Свободен' AND NOT EXISTS
          (
              SELECT 1 FROM dbo.Placements p
              WHERE p.RoomId = r.Id AND p.Status = N'Заселён' AND p.ActualCheckOut IS NULL
          ))
  )
ORDER BY r.Name;", connection);
        command.Parameters.Add("@search", SqlDbType.NVarChar, 100).Value = search;
        command.Parameters.Add("@pattern", SqlDbType.NVarChar, 120).Value = "%" + search + "%";
        command.Parameters.Add("@status", SqlDbType.NVarChar, 20).Value = status;

        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static DataTable GetForCombo()
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT Id, Name, PricePerDay
FROM dbo.Rooms
WHERE IsDeleted = 0
ORDER BY Name;", connection);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static int Add(string name, decimal price)
    {
        Validation.ValidateRoom(name, price);
        name = Validation.Required(name, "Название номера", 100);

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            int id;
            using (var command = new SqlCommand(@"
INSERT INTO dbo.Rooms (Name, PricePerDay, IsDeleted)
VALUES (@name, @price, 0);
SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction))
            {
                command.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = name;
                command.Parameters.Add("@price", SqlDbType.Decimal).Value = price;
                command.Parameters["@price"].Precision = 10;
                command.Parameters["@price"].Scale = 2;
                id = Convert.ToInt32(command.ExecuteScalar());
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Создание",
                "Номера", $"Добавлен номер «{name}», цена {price:0.00} руб./сут.");
            transaction.Commit();
            return id;
        }
        catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
        {
            try { transaction.Rollback(); } catch { }
            throw new InvalidOperationException("Номер с таким названием уже существует.", ex);
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static void Update(int id, string name, decimal price)
    {
        Validation.ValidateRoom(name, price);
        name = Validation.Required(name, "Название номера", 100);

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            using (var command = new SqlCommand(@"
UPDATE dbo.Rooms
SET Name = @name, PricePerDay = @price
WHERE Id = @id AND IsDeleted = 0;", connection, transaction))
            {
                command.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = name;
                command.Parameters.Add("@price", SqlDbType.Decimal).Value = price;
                command.Parameters["@price"].Precision = 10;
                command.Parameters["@price"].Scale = 2;
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                if (command.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("Номер не найден или уже удалён.");
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Изменение",
                "Номера", $"Изменён номер «{name}», цена {price:0.00} руб./сут.");
            transaction.Commit();
        }
        catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
        {
            try { transaction.Rollback(); } catch { }
            throw new InvalidOperationException("Номер с таким названием уже существует.", ex);
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static void Delete(int id)
    {
        if (Session.CurrentUser == null || !Session.CurrentUser.IsAdmin)
            throw new InvalidOperationException("Удаление записей доступно только администратору.");

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            string name;
            using (var info = new SqlCommand(@"
SELECT Name FROM dbo.Rooms WITH (UPDLOCK, HOLDLOCK)
WHERE Id = @id AND IsDeleted = 0;", connection, transaction))
            {
                info.Parameters.Add("@id", SqlDbType.Int).Value = id;
                var value = info.ExecuteScalar();
                if (value == null)
                    throw new InvalidOperationException("Номер не найден или уже удалён.");
                name = Convert.ToString(value);
            }

            using (var active = new SqlCommand(@"
SELECT COUNT(1) FROM dbo.Placements
WHERE RoomId = @id AND Status IN (N'Оформлен', N'Заселён');", connection, transaction))
            {
                active.Parameters.Add("@id", SqlDbType.Int).Value = id;
                if (Convert.ToInt32(active.ExecuteScalar()) > 0)
                    throw new InvalidOperationException(
                        "Нельзя удалить номер, у которого есть активное размещение (Оформлен или Заселён).");
            }

            using (var command = new SqlCommand(
                       "UPDATE dbo.Rooms SET IsDeleted = 1 WHERE Id = @id AND IsDeleted = 0;",
                       connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                command.ExecuteNonQuery();
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Удаление",
                "Номера", $"Логически удалён номер «{name}».");
            transaction.Commit();
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }
}
