using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using ShoeStoreApp.Models;
using ShoeStoreApp.Services;

namespace ShoeStoreApp.Pages
{
    /// <summary>
    /// Страница добавления/редактирования товара
    /// Доступна только администратору
    /// </summary>
    public partial class ProductEditPage : Page
    {
        // Приватные поля класса
        private readonly MainWindow _mainWindow;           // Ссылка на главное окно для навигации
        private readonly DatabaseService _db;              // Сервис для работы с БД
        private readonly User _user;                       // Текущий пользователь (администратор)
        private readonly int? _productId;                  // ID товара (null = новый товар, есть = редактирование)

        private List<Category> _categories;                // Список всех категорий из БД
        private List<Manufacturer> _manufacturers;         // Список всех производителей из БД
        private string _selectedImagePath;                 // Путь к выбранному новому изображению

        // Путь к папке для сохранения изображений товаров
        // ProductImages - создается в папке с программой
        private readonly string _imageFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProductImages");

        /// <summary>
        /// Конструктор страницы
        /// </summary>
        /// <param name="mainWindow">Главное окно</param>
        /// <param name="user">Текущий пользователь (администратор)</param>
        /// <param name="productId">ID товара (null = новый товар, число = редактирование)</param>
        public ProductEditPage(MainWindow mainWindow, User user, int? productId)
        {
            // Инициализация компонентов страницы (из XAML)
            InitializeComponent();

            // Сохраняем переданные параметры
            _mainWindow = mainWindow;
            _db = new DatabaseService();
            _user = user;
            _productId = productId;

            // Создаем папку для изображений, если её нет
            // Directory.Exists - проверяет существование папки
            if (!Directory.Exists(_imageFolder))
            {
                Directory.CreateDirectory(_imageFolder);  // Создаем папку
            }

            // Загружаем списки категорий и производителей из БД
            LoadCategories();      // Заполняем выпадающий список категорий
            LoadManufacturers();   // Заполняем выпадающий список производителей

            // Если передан ID товара - загружаем его данные для редактирования
            if (productId.HasValue)  // HasValue = true если productId не null
            {
                LoadProduct(productId.Value);  // Загружаем данные товара
            }
            else
            {
                // Если это новый товар - скрываем кнопку "Удалить"
                btnDelete.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>
        /// Загрузка категорий из базы данных
        /// Заполняет выпадающий список cmbCategory
        /// </summary>
        private void LoadCategories()
        {
            // Создаем пустой список для категорий
            _categories = new List<Category>();

            // SQL запрос для получения всех категорий
            string sql = "SELECT CategoryID, CategoryName FROM Categories";

            // Открываем подключение к БД
            using (var conn = _db.GetConnection())
            {
                conn.Open();  // Открываем соединение

                // Создаем команду для выполнения SQL запроса
                using (var cmd = new SqlCommand(sql, conn))
                {
                    // Выполняем запрос и получаем результат
                    using (var reader = cmd.ExecuteReader())
                    {
                        // Читаем все строки результата
                        while (reader.Read())
                        {
                            // Создаем объект Category и добавляем в список
                            _categories.Add(new Category
                            {
                                CategoryID = reader.GetInt32(0),   // Первое поле - CategoryID
                                CategoryName = reader.GetString(1)  // Второе поле - CategoryName
                            });
                        }
                    }
                }
            }

            // Привязываем список категорий к ComboBox
            cmbCategory.ItemsSource = _categories;
            cmbCategory.DisplayMemberPath = "CategoryName";      // Что показывать пользователю
            cmbCategory.SelectedValuePath = "CategoryID";        // Что хранить как значение
        }

        /// <summary>
        /// Загрузка производителей из базы данных
        /// Заполняет выпадающий список cmbManufacturer
        /// </summary>
        private void LoadManufacturers()
        {
            // Создаем пустой список для производителей
            _manufacturers = new List<Manufacturer>();

            // SQL запрос для получения всех производителей
            string sql = "SELECT ManufacturerID, ManufacturerName FROM Manufacturers";

            // Открываем подключение к БД
            using (var conn = _db.GetConnection())
            {
                conn.Open();  // Открываем соединение

                // Создаем команду для выполнения SQL запроса
                using (var cmd = new SqlCommand(sql, conn))
                {
                    // Выполняем запрос и получаем результат
                    using (var reader = cmd.ExecuteReader())
                    {
                        // Читаем все строки результата
                        while (reader.Read())
                        {
                            // Создаем объект Manufacturer и добавляем в список
                            _manufacturers.Add(new Manufacturer
                            {
                                ManufacturerID = reader.GetInt32(0),   // Первое поле - ManufacturerID
                                ManufacturerName = reader.GetString(1)  // Второе поле - ManufacturerName
                            });
                        }
                    }
                }
            }

            // Привязываем список производителей к ComboBox
            cmbManufacturer.ItemsSource = _manufacturers;
            cmbManufacturer.DisplayMemberPath = "ManufacturerName";   // Что показывать пользователю
            cmbManufacturer.SelectedValuePath = "ManufacturerID";     // Что хранить как значение
        }

        /// <summary>
        /// Загрузка данных товара для редактирования
        /// </summary>
        /// <param name="productId">ID товара для загрузки</param>
        private void LoadProduct(int productId)
        {
            // SQL запрос для получения товара по ID
            string sql = @"
                SELECT ProductID, ProductName, CategoryID, Description, 
                       ManufacturerID, Supplier, Price, Unit, Quantity, Discount, ImagePath
                FROM Products WHERE ProductID = @ProductID";

            // Открываем подключение к БД
            using (var conn = _db.GetConnection())
            {
                conn.Open();  // Открываем соединение

                // Создаем команду с параметром
                using (var cmd = new SqlCommand(sql, conn))
                {
                    // Добавляем параметр @ProductID со значением productId
                    cmd.Parameters.AddWithValue("@ProductID", productId);

                    // Выполняем запрос и получаем результат
                    using (var reader = cmd.ExecuteReader())
                    {
                        // Если данные найдены (Read() вернул true)
                        if (reader.Read())
                        {
                            // Заполняем поля формы данными из БД
                            txtID.Text = reader.GetInt32(0).ToString();           // ProductID
                            txtName.Text = reader.GetString(1);                   // ProductName
                            cmbCategory.SelectedValue = reader.GetInt32(2);       // CategoryID
                            txtDescription.Text = reader.IsDBNull(3) ? "" : reader.GetString(3);  // Description (может быть NULL)
                            cmbManufacturer.SelectedValue = reader.GetInt32(4);   // ManufacturerID
                            txtSupplier.Text = reader.IsDBNull(5) ? "" : reader.GetString(5);     // Supplier (может быть NULL)
                            txtPrice.Text = reader.GetDecimal(6).ToString();      // Price
                            txtUnit.Text = reader.IsDBNull(7) ? "шт" : reader.GetString(7);      // Unit (по умолчанию "шт")
                            txtQuantity.Text = reader.GetInt32(8).ToString();     // Quantity
                            txtDiscount.Text = reader.GetDecimal(9).ToString();   // Discount

                            // Получаем путь к изображению (может быть NULL)
                            string imagePath = reader.IsDBNull(10) ? null : reader.GetString(10);

                            // Если изображение существует - показываем его
                            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
                            {
                                txtImagePath.Text = imagePath;           // Показываем путь
                                LoadImagePreview(imagePath);             // Загружаем превью
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Обработчик кнопки "Выбрать" - выбор изображения
        /// Открывает диалог выбора файла
        /// </summary>
        private void SelectImage_Click(object sender, RoutedEventArgs e)
        {
            // Создаем диалог выбора файла
            var dialog = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp",  // Разрешенные форматы
                Title = "Выберите фото товара"                    // Заголовок окна
            };

            // Если пользователь выбрал файл и нажал "ОК"
            if (dialog.ShowDialog() == true)
            {
                _selectedImagePath = dialog.FileName;              // Сохраняем путь к выбранному файлу
                txtImagePath.Text = _selectedImagePath;           // Показываем путь в текстовом поле
                LoadImagePreview(_selectedImagePath);             // Загружаем превью изображения
            }
        }

        /// <summary>
        /// Загрузка и отображение предпросмотра изображения
        /// </summary>
        /// <param name="path">Путь к изображению</param>
        private void LoadImagePreview(string path)
        {
            try
            {
                // Создаем объект BitmapImage для загрузки изображения
                var bitmap = new BitmapImage();

                // Начинаем инициализацию
                bitmap.BeginInit();

                // Указываем путь к изображению
                bitmap.UriSource = new Uri(path);

                // Загружаем изображение полностью в память (чтобы файл не был заблокирован)
                bitmap.CacheOption = BitmapCacheOption.OnLoad;

                // Завершаем инициализацию
                bitmap.EndInit();

                // Показываем изображение в элементе imgPreview
                imgPreview.Source = bitmap;
            }
            catch
            {
                // Если не удалось загрузить изображение - показываем заглушку
                imgPreview.Source = null;
            }
        }

        /// <summary>
        /// Сохранение изображения в папку приложения
        /// </summary>
        /// <param name="sourcePath">Исходный путь к изображению</param>
        /// <param name="productName">Название товара (для имени файла)</param>
        /// <returns>Путь к сохраненному изображению или null</returns>
        private string SaveImage(string sourcePath, string productName)
        {
            // Если путь пустой или файл не существует - возвращаем null
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
                return null;

            try
            {
                // Генерируем уникальное имя файла: Название_товара_время_в_тиках.png
                // DateTime.Now.Ticks - уникальное число (количество 100-наносекундных интервалов с 1 января 0001 года)
                string fileName = $"{productName}_{DateTime.Now.Ticks}.png";

                // Полный путь к файлу в папке ProductImages
                string destPath = Path.Combine(_imageFolder, fileName);

                // Копируем файл из исходного места в папку приложения
                // true - перезаписывать, если файл уже существует
                File.Copy(sourcePath, destPath, true);

                // Возвращаем путь к сохраненному файлу
                return destPath;
            }
            catch
            {
                // Если ошибка - возвращаем null
                return null;
            }
        }

        /// <summary>
        /// Удаление старого изображения
        /// </summary>
        /// <param name="imagePath">Путь к изображению для удаления</param>
        private void DeleteOldImage(string imagePath)
        {
            // Если путь не пустой и файл существует
            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
            {
                try
                {
                    File.Delete(imagePath);  // Удаляем файл
                }
                catch
                {
                    // Игнорируем ошибки при удалении
                }
            }
        }

        /// <summary>
        /// Обработчик кнопки "Сохранить"
        /// Проверяет данные и сохраняет товар в БД
        /// </summary>
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            // ========== 1. ПРОВЕРКА ОБЯЗАТЕЛЬНЫХ ПОЛЕЙ ==========

            // Проверка наименования товара
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                txtError.Text = "Введите наименование товара!";
                return;  // Выходим, не сохраняем
            }

            // Проверка цены
            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
            {
                txtError.Text = "Цена должна быть положительным числом!";
                return;
            }

            // Проверка количества
            if (!int.TryParse(txtQuantity.Text, out int quantity) || quantity < 0)
            {
                txtError.Text = "Количество должно быть целым неотрицательным числом!";
                return;
            }

            // Проверка скидки (0-100%)
            if (!decimal.TryParse(txtDiscount.Text, out decimal discount) || discount < 0 || discount > 100)
            {
                txtError.Text = "Скидка должна быть от 0 до 100!";
                return;
            }

            // ========== 2. ОБРАБОТКА ИЗОБРАЖЕНИЯ ==========

            // Сохраняем старый путь к изображению (если есть)
            string oldImagePath = txtImagePath.Text;
            string newImagePath = null;

            // Если выбрано новое изображение - сохраняем его
            if (!string.IsNullOrEmpty(_selectedImagePath))
            {
                newImagePath = SaveImage(_selectedImagePath, txtName.Text);
            }

            // ========== 3. СОХРАНЕНИЕ В БАЗУ ДАННЫХ ==========

            try
            {
                if (_productId.HasValue)
                {
                    // Редактирование существующего товара
                    UpdateProduct(price, quantity, discount, newImagePath, oldImagePath);
                }
                else
                {
                    // Добавление нового товара
                    InsertProduct(price, quantity, discount, newImagePath);
                }

                // После успешного сохранения - возвращаемся к списку товаров
                _mainWindow.NavigateTo(new ProductListPage(_mainWindow, _user));
            }
            catch (Exception ex)
            {
                // Показываем ошибку пользователю
                txtError.Text = $"Ошибка сохранения: {ex.Message}";
            }
        }

        /// <summary>
        /// Обновление существующего товара в базе данных
        /// </summary>
        private void UpdateProduct(decimal price, int quantity, decimal discount, string newImagePath, string oldImagePath)
        {
            // SQL запрос на обновление товара
            string sql = @"
                UPDATE Products SET 
                    ProductName = @Name,
                    CategoryID = @CategoryID,
                    Description = @Description,
                    ManufacturerID = @ManufacturerID,
                    Supplier = @Supplier,
                    Price = @Price,
                    Unit = @Unit,
                    Quantity = @Quantity,
                    Discount = @Discount,
                    ImagePath = @ImagePath
                WHERE ProductID = @ProductID";

            // Открываем подключение к БД
            using (var conn = _db.GetConnection())
            {
                conn.Open();  // Открываем соединение

                // Создаем команду с параметрами
                using (var cmd = new SqlCommand(sql, conn))
                {
                    // Добавляем параметры (защита от SQL инъекций)
                    cmd.Parameters.AddWithValue("@ProductID", int.Parse(txtID.Text));
                    cmd.Parameters.AddWithValue("@Name", txtName.Text);
                    cmd.Parameters.AddWithValue("@CategoryID", cmbCategory.SelectedValue ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(txtDescription.Text) ? DBNull.Value : (object)txtDescription.Text);
                    cmd.Parameters.AddWithValue("@ManufacturerID", cmbManufacturer.SelectedValue ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Supplier", string.IsNullOrEmpty(txtSupplier.Text) ? DBNull.Value : (object)txtSupplier.Text);
                    cmd.Parameters.AddWithValue("@Price", price);
                    cmd.Parameters.AddWithValue("@Unit", string.IsNullOrEmpty(txtUnit.Text) ? "шт" : txtUnit.Text);
                    cmd.Parameters.AddWithValue("@Quantity", quantity);
                    cmd.Parameters.AddWithValue("@Discount", discount);
                    cmd.Parameters.AddWithValue("@ImagePath", string.IsNullOrEmpty(newImagePath) ? (object)DBNull.Value : newImagePath);

                    // Выполняем запрос
                    cmd.ExecuteNonQuery();
                }
            }

            // Если загружено новое изображение - удаляем старое
            if (!string.IsNullOrEmpty(newImagePath) && !string.IsNullOrEmpty(oldImagePath) && oldImagePath != newImagePath)
            {
                DeleteOldImage(oldImagePath);
            }
        }

        /// <summary>
        /// Добавление нового товара в базу данных
        /// </summary>
        private void InsertProduct(decimal price, int quantity, decimal discount, string imagePath)
        {
            // SQL запрос на вставку нового товара
            string sql = @"
                INSERT INTO Products (ProductName, CategoryID, Description, ManufacturerID, 
                                       Supplier, Price, Unit, Quantity, Discount, ImagePath)
                VALUES (@Name, @CategoryID, @Description, @ManufacturerID, 
                        @Supplier, @Price, @Unit, @Quantity, @Discount, @ImagePath)";

            // Открываем подключение к БД
            using (var conn = _db.GetConnection())
            {
                conn.Open();  // Открываем соединение

                // Создаем команду с параметрами
                using (var cmd = new SqlCommand(sql, conn))
                {
                    // Добавляем параметры
                    cmd.Parameters.AddWithValue("@Name", txtName.Text);
                    cmd.Parameters.AddWithValue("@CategoryID", cmbCategory.SelectedValue ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(txtDescription.Text) ? DBNull.Value : (object)txtDescription.Text);
                    cmd.Parameters.AddWithValue("@ManufacturerID", cmbManufacturer.SelectedValue ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Supplier", string.IsNullOrEmpty(txtSupplier.Text) ? DBNull.Value : (object)txtSupplier.Text);
                    cmd.Parameters.AddWithValue("@Price", price);
                    cmd.Parameters.AddWithValue("@Unit", string.IsNullOrEmpty(txtUnit.Text) ? "шт" : txtUnit.Text);
                    cmd.Parameters.AddWithValue("@Quantity", quantity);
                    cmd.Parameters.AddWithValue("@Discount", discount);
                    cmd.Parameters.AddWithValue("@ImagePath", string.IsNullOrEmpty(imagePath) ? DBNull.Value : (object)imagePath);

                    // Выполняем запрос
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Обработчик кнопки "Удалить"
        /// Удаляет товар из базы данных
        /// </summary>
        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            // Подтверждение удаления
            var result = MessageBox.Show("Удалить товар? Это действие нельзя отменить.",
                                         "Подтверждение",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning);

            // Если пользователь нажал "Нет" - выходим
            if (result != MessageBoxResult.Yes) return;

            try
            {
                // ========== 1. ПРОВЕРКА: ЕСТЬ ЛИ ТОВАР В ЗАКАЗАХ ==========
                string checkSql = "SELECT COUNT(*) FROM OrderItems WHERE ProductID = @ProductID";

                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(checkSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ProductID", int.Parse(txtID.Text));
                        int count = (int)cmd.ExecuteScalar();  // Получаем количество заказов с этим товаром

                        if (count > 0)
                        {
                            // Если товар есть в заказах - нельзя удалить
                            txtError.Text = "Нельзя удалить товар, который присутствует в заказах!";
                            return;
                        }
                    }
                }

                // ========== 2. УДАЛЕНИЕ ТОВАРА ==========
                string deleteSql = "DELETE FROM Products WHERE ProductID = @ProductID";

                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(deleteSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ProductID", int.Parse(txtID.Text));
                        cmd.ExecuteNonQuery();  // Выполняем удаление
                    }
                }

                // ========== 3. УДАЛЕНИЕ ИЗОБРАЖЕНИЯ ==========
                if (!string.IsNullOrEmpty(txtImagePath.Text) && File.Exists(txtImagePath.Text))
                {
                    DeleteOldImage(txtImagePath.Text);
                }

                // Возвращаемся к списку товаров
                _mainWindow.NavigateTo(new ProductListPage(_mainWindow, _user));
            }
            catch (Exception ex)
            {
                // Показываем ошибку
                txtError.Text = $"Ошибка удаления: {ex.Message}";
            }
        }

        /// <summary>
        /// Обработчик кнопки "Назад"
        /// Возвращает на страницу списка товаров без сохранения
        /// </summary>
        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _mainWindow.NavigateTo(new ProductListPage(_mainWindow, _user));
        }
    }
}