using Microsoft.Data.SqlClient;

namespace ShoeStoreApp.Services
{
    /// <summary>
    /// Сервис для работы с базой данных
    /// </summary>
    public class DatabaseService
    {
        // Windows авторизация (Trusted_Connection = True)
        private readonly string _connectionString = @"Server=DESKTOP-EBMNJB3\SQLEXPRESS;Database=ShoeStoreDB;Trusted_Connection=True;TrustServerCertificate=True;";

        /// <summary>
        /// Получить новое подключение к базе данных
        /// </summary>
        public SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        /// <summary>
        /// Проверка подключения
        /// </summary>
        public bool TestConnection()
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}