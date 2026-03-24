namespace ShoeStoreApp.Models
{
    /// <summary>
    /// Производитель товара (Nike, Adidas и т.д.)
    /// Соответствует таблице Manufacturers в БД
    /// </summary>
    public class Manufacturer
    {
        public int ManufacturerID { get; set; }      // ID производителя
        public string ManufacturerName { get; set; } // Название производителя
    }
}