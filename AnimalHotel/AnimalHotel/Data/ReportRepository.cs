using System.Data;
using Microsoft.Data.SqlClient;

namespace AnimalHotel.Data;

public static class ReportRepository
{
    public static DataTable GetOccupiedRooms()
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT r.Name AS [Номер],
       c.AnimalName AS [Кличка животного],
       c.FullName AS [Владелец],
       CONVERT(date, p.ActualCheckIn) AS [Дата заезда],
       p.PricePerDay AS [Цена за сутки]
FROM dbo.Placements p
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
WHERE p.Status = N'Заселён'
  AND p.ActualCheckOut IS NULL
ORDER BY r.Name;", connection);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static DataTable GetPlacements(DateTime from, DateTime to)
    {
        if (from.Date > to.Date)
            throw new ArgumentException("Начало периода не может быть позже окончания.");

        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT c.AnimalName AS [Кличка животного],
       c.FullName AS [Владелец],
       r.Name AS [Номер],
       p.PlannedCheckIn AS [План заезда],
       p.PlannedCheckOut AS [План выезда],
       p.ActualCheckIn AS [Факт заезда],
       p.ActualCheckOut AS [Факт выезда],
       p.TotalAmount AS [Итоговая сумма],
       p.Status AS [Статус]
FROM dbo.Placements p
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
WHERE p.Status <> N'Отменено'
  AND p.PlannedCheckIn >= @from
  AND p.PlannedCheckIn <= @to
ORDER BY p.PlannedCheckIn, r.Name;", connection);
        command.Parameters.Add("@from", SqlDbType.Date).Value = from.Date;
        command.Parameters.Add("@to", SqlDbType.Date).Value = to.Date;
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static DataTable GetPayments(DateTime from, DateTime to)
    {
        if (from.Date > to.Date)
            throw new ArgumentException("Начало периода не может быть позже окончания.");

        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT c.AnimalName AS [Кличка животного],
       c.FullName AS [Владелец],
       r.Name AS [Номер],
       p.PaidDate AS [Дата оплаты],
       ISNULL(p.TotalAmount, 0) AS [Сумма],
       p.Status AS [Статус]
FROM dbo.Placements p
INNER JOIN dbo.Clients c ON c.Id = p.ClientId
INNER JOIN dbo.Rooms r ON r.Id = p.RoomId
WHERE p.IsPaid = 1
  AND p.PaidDate >= @from
  AND p.PaidDate <= @to
  AND p.Status <> N'Отменено'
ORDER BY p.PaidDate, r.Name;", connection);
        command.Parameters.Add("@from", SqlDbType.Date).Value = from.Date;
        command.Parameters.Add("@to", SqlDbType.Date).Value = to.Date;
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }
}
