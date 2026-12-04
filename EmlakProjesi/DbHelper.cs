
using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>
/// Tüm veritabanı işlemlerinin geçtiği veri erişim katmanı.
/// </summary>
public static class DbHelper
{
    public const string ConnectionString =
        @"Server=localhost\SQLEXPRESS;Database=EmlakDB;Trusted_Connection=True;TrustServerCertificate=True;";

    // Aktif veritabanının adı
    public static string VeritabaniAdi =>
        new SqlConnectionStringBuilder(ConnectionString).InitialCatalog;

    // SQL Server sistem veritabanı bağlantısı
    private static string MasterConnectionString
    {
        get
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString)
            {
                InitialCatalog = "master"
            };

            return builder.ConnectionString;
        }
    }

    // SELECT işlemleri
    public static DataTable GetTable(
        string sql,
        params SqlParameter[] prm)
    {
        return Run(sql, CommandType.Text, ConnectionString, 30, prm);
    }

    // Stored procedure SELECT işlemleri
    public static DataTable CallSP(
        string spAdi,
        params SqlParameter[] prm)
    {
        return Run(spAdi, CommandType.StoredProcedure, ConnectionString, 30, prm);
    }

    // INSERT / UPDATE / DELETE
    public static int Execute(
        string sql,
        params SqlParameter[] prm)
    {
        return ExecuteInternal(
            sql, CommandType.Text, ConnectionString, 30, prm);
    }

    // Stored procedure INSERT / UPDATE / DELETE
    public static int ExecuteSP(
        string spAdi,
        params SqlParameter[] prm)
    {
        return ExecuteInternal(
            spAdi, CommandType.StoredProcedure, ConnectionString, 30, prm);
    }

    // Tek değer döndürür
    public static object? Scalar(
        string sql,
        params SqlParameter[] prm)
    {
        using var con = new SqlConnection(ConnectionString);
        using var cmd = new SqlCommand(sql, con);

        if (prm.Length > 0)
            cmd.Parameters.AddRange(prm);

        con.Open();
        return cmd.ExecuteScalar();
    }

    // Master veritabanında SELECT
    public static DataTable GetTableMaster(
        string sql,
        params SqlParameter[] prm)
    {
        return Run(sql, CommandType.Text, MasterConnectionString, 60, prm);
    }

    // Master veritabanında SQL çalıştırma
    public static int ExecuteMaster(
        string sql,
        int timeoutSeconds = 600,
        params SqlParameter[] prm)
    {
        return ExecuteInternal(
            sql,
            CommandType.Text,
            MasterConnectionString,
            timeoutSeconds,
            prm);
    }

    // Uzun süreli işlemler (bakım vb.)
    public static int ExecuteUzun(
        string sql,
        int timeoutSeconds = 600,
        params SqlParameter[] prm)
    {
        return ExecuteInternal(
            sql,
            CommandType.Text,
            ConnectionString,
            timeoutSeconds,
            prm);
    }

    // Bağlantı testi
    public static bool BaglantiTest(out string hata)
    {
        try
        {
            using var con = new SqlConnection(ConnectionString);
            con.Open();

            hata = "";
            return true;
        }
        catch (Exception ex)
        {
            hata = ex.Message;
            return false;
        }
    }

    // Ortak SELECT metodu
    private static DataTable Run(
        string text,
        CommandType tip,
        string connectionString,
        int timeoutSeconds,
        SqlParameter[] prm)
    {
        using var con = new SqlConnection(connectionString);

        using var cmd = new SqlCommand(text, con)
        {
            CommandType = tip,
            CommandTimeout = timeoutSeconds
        };

        if (prm.Length > 0)
            cmd.Parameters.AddRange(prm);

        var dt = new DataTable();

        using var da = new SqlDataAdapter(cmd);
        da.Fill(dt);

        return dt;
    }

    // Ortak INSERT / UPDATE / DELETE metodu
    private static int ExecuteInternal(
        string text,
        CommandType tip,
        string connectionString,
        int timeoutSeconds,
        SqlParameter[] prm)
    {
        using var con = new SqlConnection(connectionString);

        using var cmd = new SqlCommand(text, con)
        {
            CommandType = tip,
            CommandTimeout = timeoutSeconds
        };

        if (prm.Length > 0)
            cmd.Parameters.AddRange(prm);

        con.Open();

        return cmd.ExecuteNonQuery();
    }
}
