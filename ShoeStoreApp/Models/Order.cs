using System;

namespace ShoeStoreApp.Models
{
    /// <summary>
    /// Заказ покупателя
    /// Соответствует таблице Orders в БД
    /// </summary>
    public class Order
    {
        public int OrderID { get; set; }           // ID заказа
        public int UserID { get; set; }            // ID пользователя, оформившего заказ
        public string OrderNumber { get; set; }    // Номер заказа (уникальный)
        public int StatusID { get; set; }          // ID статуса заказа
        public string PickupAddress { get; set; }  // Адрес пункта выдачи
        public DateTime OrderDate { get; set; }    // Дата создания заказа
        public DateTime? IssueDate { get; set; }   // Дата выдачи заказа (может быть null)
    }
}