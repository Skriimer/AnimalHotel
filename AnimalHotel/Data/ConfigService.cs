using System.Configuration;
using Microsoft.Data.SqlClient;

namespace AnimalHotel.Data;

public static class ConfigService
{
    public const string ConnectionStringName = "AnimalHotelDb";

    public static string GetConnectionString()
    {
        var setting = ConfigurationManager.ConnectionStrings[ConnectionStringName];
        if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
        {
            throw new InvalidOperationException("В App.config не найдена строка подключения AnimalHotelDb.");
        }

        return setting.ConnectionString;
    }

    public static SqlConnectionStringBuilder GetBuilder()
    {
        return new SqlConnectionStringBuilder(GetConnectionString());
    }

    public static void Save(string server, string database, string login, string password,
        bool trustCertificate = true)
    {
        if (string.IsNullOrWhiteSpace(server))
            throw new ArgumentException("Укажите сервер.");
        if (string.IsNullOrWhiteSpace(database))
            throw new ArgumentException("Укажите базу данных.");
        if (string.IsNullOrWhiteSpace(login))
            throw new ArgumentException("Укажите логин SQL Server.");

        var builder = new SqlConnectionStringBuilder
        {
            DataSource = server.Trim(),
            InitialCatalog = database.Trim(),
            UserID = login.Trim(),
            Password = password ?? string.Empty,
            IntegratedSecurity = false,
            Encrypt = true,
            TrustServerCertificate = trustCertificate,
            ConnectTimeout = 15,
            ApplicationName = "AnimalHotel"
        };

        var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
        var section = config.ConnectionStrings;
        var item = section.ConnectionStrings[ConnectionStringName];

        if (item == null)
        {
            section.ConnectionStrings.Add(new ConnectionStringSettings(
                ConnectionStringName, builder.ConnectionString, "Microsoft.Data.SqlClient"));
        }
        else
        {
            item.ConnectionString = builder.ConnectionString;
            item.ProviderName = "Microsoft.Data.SqlClient";
        }

        config.Save(ConfigurationSaveMode.Modified);
        ConfigurationManager.RefreshSection("connectionStrings");
    }

    public static SqlConnectionStringBuilder BuildTemporary(string server, string database, string login, string password,
        bool trustCertificate = true)
    {
        return new SqlConnectionStringBuilder
        {
            DataSource = server.Trim(),
            InitialCatalog = database.Trim(),
            UserID = login.Trim(),
            Password = password ?? string.Empty,
            IntegratedSecurity = false,
            Encrypt = true,
            TrustServerCertificate = trustCertificate,
            ConnectTimeout = 15,
            ApplicationName = "AnimalHotel"
        };
    }
}
