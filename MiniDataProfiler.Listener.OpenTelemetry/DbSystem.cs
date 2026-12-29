namespace MiniDataProfiler.Listener.OpenTelemetry;

internal static class DbSystem
{
    public static string GetName(object provider) =>
        provider.GetType().Namespace switch
        {
            "Microsoft.Data.Sqlite" or "System.Data.SQLite" => "sqlite",
            "Npgsql" => "postgresql",
            "MySqlConnector" or "MySql.Data.MySqlClient" => "mysql",
            "Microsoft.Data.SqlClient" or "System.Data.SqlClient" => "microsoft.sql_server",
            "Oracle.ManagedDataAccess.Client" or "Oracle.DataAccess.Client" => "oracle.db",
            _ => "other_sql"
        };
}
