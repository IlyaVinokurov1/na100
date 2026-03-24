using System;

namespace ShoeStoreApp.Models
{
    /// <summary>
    /// Товар (обувь)
    /// Соответствует таблице Products в БД
    /// </summary>
    public class Product
    {
        public int ProductID { get; set; }          // ID товара
        public string ProductName { get; set; }     // Наименование товара
        public int CategoryID { get; set; }         // ID категории (внешний ключ)
        public string Description { get; set; }     // Описание товара
        public int ManufacturerID { get; set; }     // ID производителя (внешний ключ)
        public string Supplier { get; set; }        // Поставщик
        public decimal Price { get; set; }          // Цена
        public string Unit { get; set; }            // Единица измерения (шт)
        public int Quantity { get; set; }           // Количество на складе
        public decimal Discount { get; set; }       // Скидка в процентах (0-100)
        public string ImagePath { get; set; }       // Путь к изображению

        // Вспомогательное свойство - итоговая цена со скидкой
        // НЕ хранится в БД, вычисляется на лету
        public decimal FinalPrice => Price * (1 - Discount / 100);

        // Вспомогательное свойство - есть ли скидка больше 15%
        public bool HasHighDiscount => Discount > 15;

        // Вспомогательное свойство - товар отсутствует на складе
        public bool IsOutOfStock => Quantity == 0;
    }
}