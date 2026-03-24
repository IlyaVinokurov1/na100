using System;

namespace ShoeStoreApp.Models
{
    /// <summary>
    /// Пользователь системы
    /// Соответствует таблице Users в БД
    /// </summary>
    public class User
    {
        public int UserID { get; set; }           // ID пользователя (первичный ключ)
        public string Login { get; set; }         // Логин для входа
        public string Password { get; set; }      // Пароль
        public string FullName { get; set; }      // ФИО пользователя
        public string Role { get; set; }          // Роль: Guest, Client, Manager, Admin
    }
}