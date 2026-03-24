namespace ShoeStoreApp.Models
{
    /// <summary>
    /// Статус заказа (Новый, В обработке, Выдан и т.д.)
    /// Соответствует таблице OrderStatuses в БД
    /// </summary>
    public class OrderStatus
    {
        public int StatusID { get; set; }      // ID статуса
        public string StatusName { get; set; } // Название статуса
    }
}