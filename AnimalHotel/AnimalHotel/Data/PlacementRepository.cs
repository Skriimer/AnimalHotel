using System.Data;
using Microsoft.Data.SqlClient;

namespace AnimalHotel.Data;

public sealed class CheckoutPreview
{
    public int Id { get; set; }
    public string AnimalName { get; set; }
    public string OwnerName { get; set; }
    public string RoomName { get; set; }
    public DateTime ActualCheckIn { get; set; }
    public DateTime ActualCheckOut { get; set; }
    public int Days { get; set; }
    public decimal PricePerDay { get; set; }
    public decimal TotalAmount { get; set; }
}

public static class PlacementRepository
{
    public const string StatusPending = "Оформлен";
    public const string StatusCheckedIn = "Заселён";
    public const string StatusCompleted = "Завершено";
    public const string StatusCancelled = "Отменено";

    public static DataTable GetAll(string search = null, int roomId = 0, string status = "Все")
    {
        search = (search ?? string.Empty).Trim();
        status = string.IsNullOrWhiteSpace(status) ? "Все" : status;

        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT p.Id,
       p.ClientId,
       p.RoomId,
       c.AnimalName AS [Кличка животного],
       c.FullName AS [Владелец],
       r.Name AS [Номер],
       p.PlannedCheckIn AS [План заезда],
       p.PlannedCheckOut AS [План выезда],
       p.ActualCheckIn AS [Факт заезда],
       p.ActualCheckOut AS [Факт выезда],
       p.PricePerDay AS [Цена за сутки],
       p.TotalAmount AS [Итоговая сумма],
       p.Status AS [Статус],
       p.IsPaid,
       CASE p.IsPaid WHEN 1 THEN N'Оплачено' ELSE N'Не оплачено' END AS [Оплата],
       p.PaidDate AS [Дата оплаты]
FROM dbo.Placements p
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
WHERE (@search = N'' OR c.FullName LIKE @pattern OR c.AnimalName LIKE @pattern)
  AND (@roomId = 0 OR p.RoomId = @roomId)
  AND (@status = N'Все' OR p.Status = @status)
ORDER BY
    CASE p.Status
        WHEN N'Заселён' THEN 0
        WHEN N'Оформлен' THEN 1
        WHEN N'Завершено' THEN 2
        ELSE 3
    END,
    p.PlannedCheckIn DESC,
    p.Id DESC;", connection);
        command.Parameters.Add("@search", SqlDbType.NVarChar, 200).Value = search;
        command.Parameters.Add("@pattern", SqlDbType.NVarChar, 220).Value = "%" + search + "%";
        command.Parameters.Add("@roomId", SqlDbType.Int).Value = roomId;
        command.Parameters.Add("@status", SqlDbType.NVarChar, 20).Value = status;

        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static DataTable GetPayments(string search = null, string paidState = "Все")
    {
        search = (search ?? string.Empty).Trim();
        paidState = string.IsNullOrWhiteSpace(paidState) ? "Все" : paidState;

        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT p.Id,
       c.AnimalName AS [Кличка животного],
       c.FullName AS [Владелец],
       r.Name AS [Номер],
       p.ActualCheckIn AS [Факт заезда],
       p.ActualCheckOut AS [Факт выезда],
       p.TotalAmount AS [Итоговая сумма],
       p.Status AS [Статус],
       CASE p.IsPaid WHEN 1 THEN N'Оплачено' ELSE N'Не оплачено' END AS [Оплата],
       p.PaidDate AS [Дата оплаты]
FROM dbo.Placements p
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
WHERE (@search = N'' OR c.FullName LIKE @pattern OR c.AnimalName LIKE @pattern)
  AND
  (
      @paidState = N'Все'
      OR (@paidState = N'Оплачено' AND p.IsPaid = 1)
      OR (@paidState = N'Не оплачено' AND p.IsPaid = 0)
  )
ORDER BY p.PlannedCheckIn DESC, p.Id DESC;", connection);
        command.Parameters.Add("@search", SqlDbType.NVarChar, 200).Value = search;
        command.Parameters.Add("@pattern", SqlDbType.NVarChar, 220).Value = "%" + search + "%";
        command.Parameters.Add("@paidState", SqlDbType.NVarChar, 20).Value = paidState;

        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static int Create(int clientId, int roomId, DateTime plannedCheckIn, DateTime plannedCheckOut)
    {
        plannedCheckIn = plannedCheckIn.Date;
        plannedCheckOut = plannedCheckOut.Date;

        if (plannedCheckIn < DateTime.Today)
            throw new InvalidOperationException("Плановая дата заезда не может быть раньше сегодняшней.");
        if (plannedCheckOut <= plannedCheckIn)
            throw new InvalidOperationException("Плановая дата выезда должна быть позже даты заезда.");

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            decimal price;
            string roomName;
            using (var room = new SqlCommand(@"
SELECT Name, PricePerDay
FROM dbo.Rooms WITH (UPDLOCK, HOLDLOCK)
WHERE Id = @id AND IsDeleted = 0;", connection, transaction))
            {
                room.Parameters.Add("@id", SqlDbType.Int).Value = roomId;
                using var reader = room.ExecuteReader();
                if (!reader.Read())
                    throw new InvalidOperationException("Выбранный номер не найден или удалён.");
                roomName = reader.GetString(0);
                price = reader.GetDecimal(1);
            }

            string clientName;
            string animalName;
            using (var client = new SqlCommand(@"
SELECT FullName, AnimalName
FROM dbo.Clients WITH (UPDLOCK, HOLDLOCK)
WHERE Id = @id AND IsDeleted = 0;", connection, transaction))
            {
                client.Parameters.Add("@id", SqlDbType.Int).Value = clientId;
                using var reader = client.ExecuteReader();
                if (!reader.Read())
                    throw new InvalidOperationException("Выбранный клиент не найден или удалён.");
                clientName = reader.GetString(0);
                animalName = reader.GetString(1);
            }

            using (var active = new SqlCommand(@"
SELECT COUNT(1)
FROM dbo.Placements WITH (UPDLOCK, HOLDLOCK)
WHERE ClientId = @clientId AND Status IN (N'Оформлен', N'Заселён');", connection, transaction))
            {
                active.Parameters.Add("@clientId", SqlDbType.Int).Value = clientId;
                if (Convert.ToInt32(active.ExecuteScalar()) > 0)
                    throw new InvalidOperationException(
                        "У этого животного уже есть активное размещение (Оформлен или Заселён).");
            }

            using (var overlap = new SqlCommand(@"
SELECT COUNT(1)
FROM dbo.Placements WITH (UPDLOCK, HOLDLOCK)
WHERE RoomId = @roomId
  AND Status IN (N'Оформлен', N'Заселён')
  AND PlannedCheckIn < @plannedOut
  AND PlannedCheckOut > @plannedIn;", connection, transaction))
            {
                overlap.Parameters.Add("@roomId", SqlDbType.Int).Value = roomId;
                overlap.Parameters.Add("@plannedIn", SqlDbType.Date).Value = plannedCheckIn;
                overlap.Parameters.Add("@plannedOut", SqlDbType.Date).Value = plannedCheckOut;
                if (Convert.ToInt32(overlap.ExecuteScalar()) > 0)
                    throw new InvalidOperationException(
                        "Выбранный номер уже занят или имеет оформленный заезд, пересекающийся с указанным периодом.");
            }

            int id;
            using (var command = new SqlCommand(@"
INSERT INTO dbo.Placements
    (ClientId, RoomId, PlannedCheckIn, PlannedCheckOut, ActualCheckIn, ActualCheckOut,
     PricePerDay, TotalAmount, Status, IsPaid, PaidDate)
VALUES
    (@clientId, @roomId, @plannedIn, @plannedOut, NULL, NULL,
     @price, NULL, N'Оформлен', 0, NULL);
SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction))
            {
                command.Parameters.Add("@clientId", SqlDbType.Int).Value = clientId;
                command.Parameters.Add("@roomId", SqlDbType.Int).Value = roomId;
                command.Parameters.Add("@plannedIn", SqlDbType.Date).Value = plannedCheckIn;
                command.Parameters.Add("@plannedOut", SqlDbType.Date).Value = plannedCheckOut;
                command.Parameters.Add("@price", SqlDbType.Decimal).Value = price;
                command.Parameters["@price"].Precision = 10;
                command.Parameters["@price"].Scale = 2;
                id = Convert.ToInt32(command.ExecuteScalar());
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Создание размещения",
                "Размещения",
                $"Оформлен заезд: {animalName} ({clientName}), номер «{roomName}», " +
                $"{plannedCheckIn:dd.MM.yyyy}–{plannedCheckOut:dd.MM.yyyy}, цена {price:0.00} руб./сут.");
            transaction.Commit();
            return id;
        }
        catch (SqlException ex) when (ex.Number == 51001 || ex.Number == 51002)
        {
            try { transaction.Rollback(); } catch { }
            throw new InvalidOperationException(ex.Message, ex);
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static void CheckIn(int placementId)
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            string status;
            DateTime plannedCheckIn;
            int roomId;
            string roomName;
            string animalName;
            string ownerName;

            using (var command = new SqlCommand(@"
SELECT p.Status, p.PlannedCheckIn, p.RoomId, r.Name, c.AnimalName, c.FullName
FROM dbo.Placements p WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
WHERE p.Id = @id;", connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = placementId;
                using var reader = command.ExecuteReader();
                if (!reader.Read())
                    throw new InvalidOperationException("Размещение не найдено.");
                status = reader.GetString(0);
                plannedCheckIn = reader.GetDateTime(1);
                roomId = reader.GetInt32(2);
                roomName = reader.GetString(3);
                animalName = reader.GetString(4);
                ownerName = reader.GetString(5);
            }

            if (status != StatusPending)
                throw new InvalidOperationException("Заселить можно только размещение в статусе «Оформлен».");
            if (DateTime.Today < plannedCheckIn.Date)
                throw new InvalidOperationException(
                    $"Заселение невозможно раньше плановой даты заезда ({plannedCheckIn:dd.MM.yyyy}).");

            using (var busy = new SqlCommand(@"
SELECT COUNT(1)
FROM dbo.Placements WITH (UPDLOCK, HOLDLOCK)
WHERE RoomId = @roomId
  AND Id <> @id
  AND Status = N'Заселён'
  AND ActualCheckOut IS NULL;", connection, transaction))
            {
                busy.Parameters.Add("@roomId", SqlDbType.Int).Value = roomId;
                busy.Parameters.Add("@id", SqlDbType.Int).Value = placementId;
                if (Convert.ToInt32(busy.ExecuteScalar()) > 0)
                    throw new InvalidOperationException("Номер уже занят другим животным.");
            }

            using (var command = new SqlCommand(@"
UPDATE dbo.Placements
SET Status = N'Заселён', ActualCheckIn = @now
WHERE Id = @id AND Status = N'Оформлен';", connection, transaction))
            {
                command.Parameters.Add("@now", SqlDbType.DateTime).Value = DateTime.Now;
                command.Parameters.Add("@id", SqlDbType.Int).Value = placementId;
                if (command.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("Не удалось изменить статус размещения.");
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Заселение",
                "Размещения", $"Заселён {animalName} ({ownerName}) в номер «{roomName}».");
            transaction.Commit();
        }
        catch (SqlException ex) when (ex.Number == 51001 || ex.Number == 51002)
        {
            try { transaction.Rollback(); } catch { }
            throw new InvalidOperationException(ex.Message, ex);
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static CheckoutPreview GetCheckoutPreview(int placementId)
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT p.Id, p.Status, p.ActualCheckIn, p.PricePerDay,
       c.AnimalName, c.FullName, r.Name
FROM dbo.Placements p
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
WHERE p.Id = @id;", connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = placementId;

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            throw new InvalidOperationException("Размещение не найдено.");

        if (reader.GetString(1) != StatusCheckedIn)
            throw new InvalidOperationException("Выезд доступен только для размещения в статусе «Заселён».");
        if (reader.IsDBNull(2))
            throw new InvalidOperationException("У размещения не зафиксирована дата фактического заезда.");

        var now = DateTime.Now;
        var actualIn = reader.GetDateTime(2);
        if (now <= actualIn)
            throw new InvalidOperationException("Фактический выезд должен быть позже фактического заезда.");

        var price = reader.GetDecimal(3);
        var days = CalculateDays(actualIn, now);
        var total = Math.Round(price * days, 2, MidpointRounding.AwayFromZero);

        return new CheckoutPreview
        {
            Id = reader.GetInt32(0),
            ActualCheckIn = actualIn,
            ActualCheckOut = now,
            PricePerDay = price,
            Days = days,
            TotalAmount = total,
            AnimalName = reader.GetString(4),
            OwnerName = reader.GetString(5),
            RoomName = reader.GetString(6)
        };
    }

    public static CheckoutPreview Checkout(int placementId)
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            string status;
            DateTime? actualIn;
            decimal price;
            string animalName;
            string ownerName;
            string roomName;
            bool isPaid;

            using (var command = new SqlCommand(@"
SELECT p.Status, p.ActualCheckIn, p.PricePerDay, c.AnimalName, c.FullName, r.Name, p.IsPaid
FROM dbo.Placements p WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
WHERE p.Id = @id;", connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = placementId;
                using var reader = command.ExecuteReader();
                if (!reader.Read())
                    throw new InvalidOperationException("Размещение не найдено.");
                status = reader.GetString(0);
                actualIn = reader.IsDBNull(1) ? null : reader.GetDateTime(1);
                price = reader.GetDecimal(2);
                animalName = reader.GetString(3);
                ownerName = reader.GetString(4);
                roomName = reader.GetString(5);
                isPaid = reader.GetBoolean(6);
            }

            if (status != StatusCheckedIn)
                throw new InvalidOperationException("Выезд доступен только для размещения в статусе «Заселён».");
            if (!isPaid)
                throw new InvalidOperationException(
                    "Выезд запрещён: сначала отметьте оплату размещения.");
            if (!actualIn.HasValue)
                throw new InvalidOperationException("У размещения не зафиксирована дата фактического заезда.");

            var now = DateTime.Now;
            if (now <= actualIn.Value)
                throw new InvalidOperationException("Фактический выезд должен быть позже фактического заезда.");

            var days = CalculateDays(actualIn.Value, now);
            var total = Math.Round(price * days, 2, MidpointRounding.AwayFromZero);

            using (var command = new SqlCommand(@"
UPDATE dbo.Placements
SET Status = N'Завершено', ActualCheckOut = @now, TotalAmount = @total
WHERE Id = @id AND Status = N'Заселён';", connection, transaction))
            {
                command.Parameters.Add("@now", SqlDbType.DateTime).Value = now;
                command.Parameters.Add("@total", SqlDbType.Decimal).Value = total;
                command.Parameters["@total"].Precision = 12;
                command.Parameters["@total"].Scale = 2;
                command.Parameters.Add("@id", SqlDbType.Int).Value = placementId;
                if (command.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("Не удалось завершить размещение.");
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Выезд",
                "Размещения",
                $"Выезд: {animalName} ({ownerName}), номер «{roomName}». " +
                $"Суток: {days}, итог: {total:0.00} руб.");
            transaction.Commit();

            return new CheckoutPreview
            {
                Id = placementId,
                ActualCheckIn = actualIn.Value,
                ActualCheckOut = now,
                PricePerDay = price,
                Days = days,
                TotalAmount = total,
                AnimalName = animalName,
                OwnerName = ownerName,
                RoomName = roomName
            };
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static void MarkPaid(int placementId)
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            string status;
            bool isPaid;
            string animalName;
            string ownerName;
            string roomName;

            using (var command = new SqlCommand(@"
SELECT p.Status, p.IsPaid, c.AnimalName, c.FullName, r.Name
FROM dbo.Placements p WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
WHERE p.Id = @id;", connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = placementId;
                using var reader = command.ExecuteReader();
                if (!reader.Read())
                    throw new InvalidOperationException("Размещение не найдено.");
                status = reader.GetString(0);
                isPaid = reader.GetBoolean(1);
                animalName = reader.GetString(2);
                ownerName = reader.GetString(3);
                roomName = reader.GetString(4);
            }

            if (status != StatusCheckedIn)
                throw new InvalidOperationException(
                    "Оплату можно отметить для размещения в статусе «Заселён» (перед выездом).");
            if (isPaid)
                throw new InvalidOperationException("Оплата уже отмечена.");

            using (var command = new SqlCommand(@"
UPDATE dbo.Placements
SET IsPaid = 1, PaidDate = @paidDate
WHERE Id = @id AND IsPaid = 0;", connection, transaction))
            {
                command.Parameters.Add("@paidDate", SqlDbType.Date).Value = DateTime.Today;
                command.Parameters.Add("@id", SqlDbType.Int).Value = placementId;
                if (command.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("Не удалось отметить оплату.");
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Оплата",
                "Оплаты", $"Отмечена оплата: {animalName} ({ownerName}), номер «{roomName}».");
            transaction.Commit();
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static void Cancel(int placementId)
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            string status;
            string animalName;
            string ownerName;
            string roomName;
            DateTime plannedIn;
            DateTime plannedOut;

            using (var command = new SqlCommand(@"
SELECT p.Status, c.AnimalName, c.FullName, r.Name, p.PlannedCheckIn, p.PlannedCheckOut
FROM dbo.Placements p WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
WHERE p.Id = @id;", connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = placementId;
                using var reader = command.ExecuteReader();
                if (!reader.Read())
                    throw new InvalidOperationException("Размещение не найдено.");
                status = reader.GetString(0);
                animalName = reader.GetString(1);
                ownerName = reader.GetString(2);
                roomName = reader.GetString(3);
                plannedIn = reader.GetDateTime(4);
                plannedOut = reader.GetDateTime(5);
            }

            if (status != StatusPending)
                throw new InvalidOperationException("Отменить можно только заезд в статусе «Оформлен».");

            using (var command = new SqlCommand(@"
UPDATE dbo.Placements
SET Status = N'Отменено'
WHERE Id = @id AND Status = N'Оформлен';", connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = placementId;
                if (command.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("Не удалось отменить заезд.");
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Отмена заезда",
                "Размещения",
                $"Отменён заезд: {animalName} ({ownerName}), номер «{roomName}», " +
                $"{plannedIn:dd.MM.yyyy}–{plannedOut:dd.MM.yyyy}.");
            transaction.Commit();
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static int CalculateDays(DateTime checkIn, DateTime checkOut)
    {
        if (checkOut <= checkIn)
            throw new InvalidOperationException("Дата выезда должна быть позже даты заезда.");
        return Math.Max(1, (int)Math.Ceiling((checkOut - checkIn).TotalDays));
    }
}
