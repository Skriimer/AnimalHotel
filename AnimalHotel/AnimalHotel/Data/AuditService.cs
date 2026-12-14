using System.Data;
using Microsoft.Data.SqlClient;

namespace AnimalHotel.Data;

public static class AuditService
{
    public static void Log(string actionType, string entity, string description)
    {
        if (Session.CurrentUser == null) return;
        Log(Session.CurrentUser.Id, actionType, entity, description);
    }

    public static void Log(int userId, string actionType, string entity, string description)
    {
        using var connection = Db.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        InsertLog(connection, transaction, userId, actionType, entity, description);
        transaction.Commit();
    }

    public static void InsertLog(SqlConnection connection, SqlTransaction transaction, int userId,
        string actionType, string entity, string description)
    {
        using var command = new SqlCommand(@"
INSERT INTO dbo.ActionLog (UserId, [Timestamp], ActionType, Entity, Description)
VALUES (@userId, GETDATE(), @actionType, @entity, @description);", connection, transaction);
        command.Parameters.Add("@userId", SqlDbType.Int).Value = userId;
        command.Parameters.Add("@actionType", SqlDbType.NVarChar, 100).Value = (object)actionType ?? DBNull.Value;
        command.Parameters.Add("@entity", SqlDbType.NVarChar, 100).Value =
            string.IsNullOrWhiteSpace(entity) ? DBNull.Value : entity;
        command.Parameters.Add("@description", SqlDbType.NVarChar, 2000).Value =
            string.IsNullOrWhiteSpace(description) ? DBNull.Value : description;
        command.ExecuteNonQuery();
    }
}

public static class Session
{
    public static CurrentUser CurrentUser { get; set; }
}
