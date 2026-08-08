using System;
using System.Data;
using System.IO;
using Microsoft.Data.SqlClient;

// 1. EXCEPCIÓN PERSONALIZADA[cite: 6]
public class wg_PolizaInvalidaException : Exception
{
    public wg_PolizaInvalidaException(string wg_mensaje) : base(wg_mensaje) { }
}

// 2. SERVICIO DE AUDITORÍA (GREEN IT)[cite: 6]
public class wg_LoggerService
{
    public static void wg_GuardarLog(string wg_mensaje)
    {
        // Uso estricto de 'using' para liberar la memoria RAM (.Dispose)[cite: 5, 6]
        using (StreamWriter wg_sw = new StreamWriter("auditoria.txt", true))
        {
            wg_sw.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {wg_mensaje}");
        }
    }
}

// 3. CONEXIÓN A BASE DE DATOS (SINGLETON)[cite: 5]
public class wg_DatabaseConnection
{
    private static wg_DatabaseConnection wg_instance = null;
    private SqlConnection wg_connection;
    private string wg_connectionString = "Server=(localdb)\\MSSQLLocalDB;Database=SegurosDB;Trusted_Connection=True;TrustServerCertificate=True;";

    private wg_DatabaseConnection()
    {
        wg_connection = new SqlConnection(wg_connectionString);
    }

    public static wg_DatabaseConnection wg_GetInstance()
    {
        if (wg_instance == null)
            wg_instance = new wg_DatabaseConnection();
        return wg_instance;
    }

    private void wg_OpenConnection()
    {
        if (wg_connection.State == ConnectionState.Closed)
            wg_connection.Open();
    }

    private void wg_CloseConnection()
    {
        if (wg_connection.State == ConnectionState.Open)
            wg_connection.Close();
    }

    public DataTable wg_ExecuteQuery(string wg_query)
    {
        DataTable wg_dt = new DataTable();
        try
        {
            wg_OpenConnection();
            using (SqlCommand wg_cmd = new SqlCommand(wg_query, wg_connection))
            {
                using (SqlDataAdapter wg_adapter = new SqlDataAdapter(wg_cmd))
                {
                    wg_adapter.Fill(wg_dt);
                }
            }
        }
        catch (Exception wg_ex)
        {
            wg_LoggerService.wg_GuardarLog($"ERROR SQL SELECT: {wg_ex.Message}");
        }
        finally { wg_CloseConnection(); }
        return wg_dt;
    }

    public int wg_ExecuteNonQuery(string wg_query)
    {
        int wg_filas = 0;
        try
        {
            wg_OpenConnection();
            using (SqlCommand wg_cmd = new SqlCommand(wg_query, wg_connection))
            {
                wg_filas = wg_cmd.ExecuteNonQuery();
            }
        }
        catch (Exception wg_ex)
        {
            wg_LoggerService.wg_GuardarLog($"ERROR SQL INSERT/UPDATE: {wg_ex.Message}");
        }
        finally { wg_CloseConnection(); }
        return wg_filas;
    }
}