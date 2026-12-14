using System.Data;
using Microsoft.Data.SqlClient;

namespace AnimalHotel.Data;

public static class UserRepository
{
    public static CurrentUser Authenticate(string login, string password)
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT Id, Login, PasswordHash, Salt, Role, MustChangePassword
FROM dbo.Users
WHERE Login = @login;", connection);
        command.Parameters.Add("@login", SqlDbType.NVarChar, 100).Value = login ?? string.Empty;

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        var salt = reader.GetString(3);
        var hash = reader.GetString(2);
        if (!PasswordHasher.Verify(password ?? string.Empty, salt, hash))
            return null;

        return new CurrentUser
        {
            Id = reader.GetInt32(0),
            Login = reader.GetString(1),
            Role = reader.GetString(4),
            MustChangePassword = reader.GetBoolean(5)
        };
    }

    public static DataTable GetAll()
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT Id, Login, Role,
       CASE Role WHEN N'Admin' THEN N'Администратор' ELSE N'Сотрудник' END AS RoleName,
       MustChangePassword,
       CASE MustChangePassword WHEN 1 THEN N'Да' ELSE N'Нет' END AS MustChangePasswordText
FROM dbo.Users
ORDER BY Login;", connection);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static int Add(string login, string password, string role, bool mustChangePassword)
    {
        if (string.IsNullOrWhiteSpace(login))
            throw new ArgumentException("Укажите логин.");
        if (string.IsNullOrEmpty(password) || password.Length < 4)
            throw new ArgumentException("Пароль должен содержать не менее 4 символов.");
        if (role != "Admin" && role != "Employee")
            throw new ArgumentException("Некорректная роль.");

        var salt = PasswordHasher.CreateSalt();
        var hash = PasswordHasher.HashPassword(password, salt);

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            int id;
            using (var command = new SqlCommand(@"
INSERT INTO dbo.Users (Login, PasswordHash, Salt, Role, MustChangePassword)
OUTPUT INSERTED.Id
VALUES (@login, @hash, @salt, @role, @mustChange);", connection, transaction))
            {
                command.Parameters.Add("@login", SqlDbType.NVarChar, 100).Value = login.Trim();
                command.Parameters.Add("@hash", SqlDbType.NVarChar, 200).Value = hash;
                command.Parameters.Add("@salt", SqlDbType.NVarChar, 100).Value = salt;
                command.Parameters.Add("@role", SqlDbType.NVarChar, 20).Value = role;
                command.Parameters.Add("@mustChange", SqlDbType.Bit).Value = mustChangePassword;
                id = Convert.ToInt32(command.ExecuteScalar());
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Создание пользователя",
                "Пользователи", $"Добавлен пользователь {login.Trim()} ({RoleName(role)}).");
            transaction.Commit();
            return id;
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static void Update(int id, string login, string role, bool mustChangePassword,
        string newPassword = null)
    {
        if (string.IsNullOrWhiteSpace(login))
            throw new ArgumentException("Укажите логин.");
        if (role != "Admin" && role != "Employee")
            throw new ArgumentException("Некорректная роль.");

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            var oldRole = GetRole(connection, transaction, id);

            if (Session.CurrentUser != null && id == Session.CurrentUser.Id &&
                oldRole == "Admin" && role != "Admin")
                throw new InvalidOperationException("Нельзя изменить роль текущей учётной записи.");

            if (oldRole == "Admin" && role != "Admin" && CountAdmins(connection, transaction) <= 1)
                throw new InvalidOperationException("Нельзя лишить прав последнего администратора.");

            if (!string.IsNullOrEmpty(newPassword))
            {
                if (newPassword.Length < 4)
                    throw new ArgumentException("Пароль должен содержать не менее 4 символов.");

                var salt = PasswordHasher.CreateSalt();
                var hash = PasswordHasher.HashPassword(newPassword, salt);
                using var command = new SqlCommand(@"
UPDATE dbo.Users
SET Login = @login, Role = @role, MustChangePassword = @mustChange,
    Salt = @salt, PasswordHash = @hash
WHERE Id = @id;", connection, transaction);
                command.Parameters.Add("@login", SqlDbType.NVarChar, 100).Value = login.Trim();
                command.Parameters.Add("@role", SqlDbType.NVarChar, 20).Value = role;
                command.Parameters.Add("@mustChange", SqlDbType.Bit).Value = mustChangePassword;
                command.Parameters.Add("@salt", SqlDbType.NVarChar, 100).Value = salt;
                command.Parameters.Add("@hash", SqlDbType.NVarChar, 200).Value = hash;
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                command.ExecuteNonQuery();
            }
            else
            {
                using var command = new SqlCommand(@"
UPDATE dbo.Users
SET Login = @login, Role = @role, MustChangePassword = @mustChange
WHERE Id = @id;", connection, transaction);
                command.Parameters.Add("@login", SqlDbType.NVarChar, 100).Value = login.Trim();
                command.Parameters.Add("@role", SqlDbType.NVarChar, 20).Value = role;
                command.Parameters.Add("@mustChange", SqlDbType.Bit).Value = mustChangePassword;
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                command.ExecuteNonQuery();
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Изменение пользователя",
                "Пользователи", $"Изменён пользователь {login.Trim()} ({RoleName(role)}).");
            transaction.Commit();
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static void ChangeOwnPassword(int userId, string newPassword)
    {
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 4)
            throw new ArgumentException("Пароль должен содержать не менее 4 символов.");

        var salt = PasswordHasher.CreateSalt();
        var hash = PasswordHasher.HashPassword(newPassword, salt);

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            using (var command = new SqlCommand(@"
UPDATE dbo.Users
SET Salt = @salt, PasswordHash = @hash, MustChangePassword = 0
WHERE Id = @id;", connection, transaction))
            {
                command.Parameters.Add("@salt", SqlDbType.NVarChar, 100).Value = salt;
                command.Parameters.Add("@hash", SqlDbType.NVarChar, 200).Value = hash;
                command.Parameters.Add("@id", SqlDbType.Int).Value = userId;
                command.ExecuteNonQuery();
            }

            AuditService.InsertLog(connection, transaction, userId, "Смена пароля",
                "Пользователи", "Пользователь сменил свой пароль.");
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
        if (Session.CurrentUser != null && id == Session.CurrentUser.Id)
            throw new InvalidOperationException("Нельзя удалить текущую учётную запись.");

        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            var role = GetRole(connection, transaction, id);
            if (role == "Admin" && CountAdmins(connection, transaction) <= 1)
                throw new InvalidOperationException("Нельзя удалить последнего администратора.");

            string login;
            using (var getLogin = new SqlCommand("SELECT Login FROM dbo.Users WHERE Id = @id", connection, transaction))
            {
                getLogin.Parameters.Add("@id", SqlDbType.Int).Value = id;
                var value = getLogin.ExecuteScalar();
                if (value == null) throw new InvalidOperationException("Пользователь не найден.");
                login = Convert.ToString(value);
            }

            using (var command = new SqlCommand("DELETE FROM dbo.Users WHERE Id = @id", connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                command.ExecuteNonQuery();
            }

            AuditService.InsertLog(connection, transaction, Session.CurrentUser.Id, "Удаление пользователя",
                "Пользователи", $"Удалён пользователь {login}.");
            transaction.Commit();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            try { transaction.Rollback(); } catch { }
            throw new InvalidOperationException(
                "Пользователя нельзя удалить, так как в журнале есть записи с его участием.", ex);
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static DataTable GetLog(int take = 2000)
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(@"
SELECT TOP (@take)
       l.Id, l.[Timestamp] AS [Дата и время], u.Login AS [Пользователь],
       l.ActionType AS [Действие], l.Entity AS [Сущность], l.Description AS [Описание]
FROM dbo.ActionLog l
INNER JOIN dbo.Users u ON u.Id = l.UserId
ORDER BY l.[Timestamp] DESC, l.Id DESC;", connection);
        command.Parameters.Add("@take", SqlDbType.Int).Value = take;
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    private static string GetRole(SqlConnection connection, SqlTransaction transaction, int id)
    {
        using var command = new SqlCommand("SELECT Role FROM dbo.Users WHERE Id = @id", connection, transaction);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        var result = command.ExecuteScalar();
        if (result == null) throw new InvalidOperationException("Пользователь не найден.");
        return Convert.ToString(result);
    }

    private static int CountAdmins(SqlConnection connection, SqlTransaction transaction)
    {
        using var command = new SqlCommand("SELECT COUNT(1) FROM dbo.Users WHERE Role = N'Admin'",
            connection, transaction);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static string RoleName(string role) => role == "Admin" ? "Администратор" : "Сотрудник";
}
