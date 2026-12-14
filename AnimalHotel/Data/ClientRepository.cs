using System.Data;
using AnimalHotel.Helpers;
using Microsoft.Data.SqlClient;

namespace AnimalHotel.Data;

public static class ClientRepository
{
    public static DataTable GetAll(string search = null, string status = "Все")
    {
        search = (search ?? string.Empty).Trim();
        status = string.IsNullOrWhiteSpace(status) ? "Все" : status;

        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT c.Id,
       c.FullName AS [ФИО владельца],
       c.Phone AS [Телефон],
       c.Email AS [Email],
       c.Address AS [Адрес],
       c.AnimalName AS [Кличка животного],
       c.Species AS [Вид],
       c.Breed AS [Порода],
       c.AgeOrBirthDate AS [Возраст / дата рождения],
       c.Notes AS [Особые отметки],
       CASE WHEN EXISTS
            (
                SELECT 1 FROM dbo.Placements p
                WHERE p.ClientId = c.Id
                  AND p.Status = N'Заселён'
                  AND p.ActualCheckOut IS NULL
            )
            THEN N'В хостеле' ELSE N'Дома' END AS [Статус],
       c.IsDeleted
FROM dbo.Clients c
WHERE c.IsDeleted = 0
  AND (@search = N'' OR c.FullName LIKE @pattern OR c.Phone LIKE @pattern OR c.AnimalName LIKE @pattern)
  AND
  (
      @status = N'Все'
      OR (@status = N'В хостеле' AND EXISTS
          (
              SELECT 1 FROM dbo.Placements p
              WHERE p.ClientId = c.Id AND p.Status = N'Заселён' AND p.ActualCheckOut IS NULL
          ))
      OR (@status = N'Дома' AND NOT EXISTS
          (
              SELECT 1 FROM dbo.Placements p
              WHERE p.ClientId = c.Id AND p.Status = N'Заселён' AND p.ActualCheckOut IS NULL
          ))
  )
ORDER BY c.FullName, c.AnimalName;", connection);
        command.Parameters.Add("@search", SqlDbType.NVarChar, 200).Value = search;
        command.Parameters.Add("@pattern", SqlDbType.NVarChar, 220).Value = "%" + search + "%";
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
SELECT Id, FullName, AnimalName
FROM dbo.Clients
WHERE IsDeleted = 0
ORDER BY FullName, AnimalName;", connection);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static int Add(string fullName, string phone, string email, string address,
        string animalName, string species, string breed, string ageOrBirthDate, string notes)
    {
        Validation.ValidateClient(fullName, phone, email, animalName, species);
        fullName = Validation.Required(fullName, "ФИО владельца", 200);
        phone = Validation.Required(phone, "Телефон", 50);
        animalName = Validation.Required(animalName, "Кличка животного", 100);
        species = Validation.Required(species, "Вид животного", 100);
        email = Validation.Optional(email, "Email", 200);
        address = Validation.Optional(address, "Адрес", 300);
        breed = Validation.Optional(breed, "Порода", 100);
        ageOrBirthDate = Validation.Optional(ageOrBirthDate, "Возраст / дата рождения", 100);
        notes = Validation.Optional(notes, "Особые отметки", 1000);

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            int id;
            using (var command = new SqlCommand(@"
INSERT INTO dbo.Clients
    (FullName, Phone, Email, Address, AnimalName, Species, Breed, AgeOrBirthDate, Notes, IsDeleted)
VALUES
    (@fullName, @phone, @email, @address, @animalName, @species, @breed, @age, @notes, 0);
SELECT CAST(SCOPE_IDENTITY() AS INT);",
                       connection, transaction))
            {
                command.Parameters.Add("@fullName", SqlDbType.NVarChar, 200).Value = fullName;
                command.Parameters.Add("@phone", SqlDbType.NVarChar, 50).Value = phone;
                command.Parameters.Add("@email", SqlDbType.NVarChar, 200).Value = (object)email ?? DBNull.Value;
                command.Parameters.Add("@address", SqlDbType.NVarChar, 300).Value = (object)address ?? DBNull.Value;
                command.Parameters.Add("@animalName", SqlDbType.NVarChar, 100).Value = animalName;
                command.Parameters.Add("@species", SqlDbType.NVarChar, 100).Value = species;
                command.Parameters.Add("@breed", SqlDbType.NVarChar, 100).Value = (object)breed ?? DBNull.Value;
                command.Parameters.Add("@age", SqlDbType.NVarChar, 100).Value =
                    (object)ageOrBirthDate ?? DBNull.Value;
                command.Parameters.Add("@notes", SqlDbType.NVarChar, 1000).Value = (object)notes ?? DBNull.Value;
                id = Convert.ToInt32(command.ExecuteScalar());
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Создание",
                "Клиенты и животные", $"Добавлена запись: {fullName}, животное «{animalName}».");
            transaction.Commit();
            return id;
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static void Update(int id, string fullName, string phone, string email, string address,
        string animalName, string species, string breed, string ageOrBirthDate, string notes)
    {
        Validation.ValidateClient(fullName, phone, email, animalName, species);
        fullName = Validation.Required(fullName, "ФИО владельца", 200);
        phone = Validation.Required(phone, "Телефон", 50);
        animalName = Validation.Required(animalName, "Кличка животного", 100);
        species = Validation.Required(species, "Вид животного", 100);
        email = Validation.Optional(email, "Email", 200);
        address = Validation.Optional(address, "Адрес", 300);
        breed = Validation.Optional(breed, "Порода", 100);
        ageOrBirthDate = Validation.Optional(ageOrBirthDate, "Возраст / дата рождения", 100);
        notes = Validation.Optional(notes, "Особые отметки", 1000);

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            using (var command = new SqlCommand(@"
UPDATE dbo.Clients
SET FullName = @fullName,
    Phone = @phone,
    Email = @email,
    Address = @address,
    AnimalName = @animalName,
    Species = @species,
    Breed = @breed,
    AgeOrBirthDate = @age,
    Notes = @notes
WHERE Id = @id AND IsDeleted = 0;", connection, transaction))
            {
                command.Parameters.Add("@fullName", SqlDbType.NVarChar, 200).Value = fullName;
                command.Parameters.Add("@phone", SqlDbType.NVarChar, 50).Value = phone;
                command.Parameters.Add("@email", SqlDbType.NVarChar, 200).Value = (object)email ?? DBNull.Value;
                command.Parameters.Add("@address", SqlDbType.NVarChar, 300).Value = (object)address ?? DBNull.Value;
                command.Parameters.Add("@animalName", SqlDbType.NVarChar, 100).Value = animalName;
                command.Parameters.Add("@species", SqlDbType.NVarChar, 100).Value = species;
                command.Parameters.Add("@breed", SqlDbType.NVarChar, 100).Value = (object)breed ?? DBNull.Value;
                command.Parameters.Add("@age", SqlDbType.NVarChar, 100).Value =
                    (object)ageOrBirthDate ?? DBNull.Value;
                command.Parameters.Add("@notes", SqlDbType.NVarChar, 1000).Value = (object)notes ?? DBNull.Value;
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                if (command.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("Запись не найдена или уже удалена.");
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Изменение",
                "Клиенты и животные", $"Изменена запись: {fullName}, животное «{animalName}».");
            transaction.Commit();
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
            string fullName;
            string animalName;
            using (var info = new SqlCommand(@"
SELECT c.FullName, c.AnimalName
FROM dbo.Clients c WITH (UPDLOCK, HOLDLOCK)
WHERE c.Id = @id AND c.IsDeleted = 0;", connection, transaction))
            {
                info.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using var reader = info.ExecuteReader();
                if (!reader.Read())
                    throw new InvalidOperationException("Запись не найдена или уже удалена.");
                fullName = reader.GetString(0);
                animalName = reader.GetString(1);
            }

            using (var active = new SqlCommand(@"
SELECT COUNT(1) FROM dbo.Placements
WHERE ClientId = @id AND Status IN (N'Оформлен', N'Заселён');", connection, transaction))
            {
                active.Parameters.Add("@id", SqlDbType.Int).Value = id;
                if (Convert.ToInt32(active.ExecuteScalar()) > 0)
                    throw new InvalidOperationException(
                        "Нельзя удалить клиента, у которого есть активное размещение (Оформлен или Заселён).");
            }

            using (var command = new SqlCommand(
                       "UPDATE dbo.Clients SET IsDeleted = 1 WHERE Id = @id AND IsDeleted = 0;",
                       connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                command.ExecuteNonQuery();
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Удаление",
                "Клиенты и животные", $"Логически удалена запись: {fullName}, животное «{animalName}».");
            transaction.Commit();
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }
}
