namespace ShoeStoreApp.Models
{
    /// <summary>
    /// Категория товара (Кроссовки, Ботинки и т.д.)
    /// Соответствует таблице Categories в БД
    /// </summary>
    public class Category
    {
        public int CategoryID { get; set; }       // ID категории
        public string CategoryName { get; set; }  // Название категории
    }
}