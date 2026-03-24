namespace ShoeStoreApp.Models
{
    /// <summary>
    /// Позиция заказа (связь заказа и товара)
    /// Соответствует таблице OrderItems в БД
    /// </summary>
    public class OrderItem
    {
        public int OrderItemID { get; set; }   // ID позиции
        public int OrderID { get; set; }       // ID заказа (внешний ключ)
        public int ProductID { get; set; }     // ID товара (внешний ключ)
        public int Quantity { get; set; }      // Количество товара в заказе
        public decimal PriceAtOrder { get; set; } // Цена товара на момент заказа
    }
}