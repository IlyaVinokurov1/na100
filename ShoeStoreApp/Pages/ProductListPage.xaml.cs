using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using ShoeStoreApp.Services;

namespace ShoeStoreApp.Pages
{
    /// <summary>
    /// Страница со списком товаров
    /// </summary>
    public partial class ProductListPage : Page
    {
        // Приватные поля класса
        private readonly MainWindow _mainWindow;           // Ссылка на главное окно для навигации
        private readonly DatabaseService _db;              // Сервис для работы с базой данных
        private readonly Models.User _user;                // Текущий пользователь
        private List<ProductDisplay> _allProducts;         // Список всех товаров из БД
        private string _search = "";                       // Текст поиска
        private string _sort = "default";                  // Тип сортировки: default, asc, desc
        private string _filterSupplier = "";               // Выбранный поставщик для фильтра

        /// <summary>
        /// Конструктор страницы
        /// </summary>
        public ProductListPage(MainWindow mainWindow, Models.User user)
        {
            // Инициализация компонентов страницы (из XAML)
            InitializeComponent();

            // Сохраняем переданные параметры
            _mainWindow = mainWindow;
            _db = new DatabaseService();
            _user = user;

            // Отображаем ФИО пользователя в верхней панели
            if (txtUserInfo != null)
            {
                txtUserInfo.Text = user.FullName;
            }

            // Настройка видимости элементов в зависимости от роли пользователя
            if (SearchPanel != null)
            {
                if (user.Role == "Manager" || user.Role == "Admin")
                {
                    SearchPanel.Visibility = Visibility.Visible;  // Менеджер и админ видят панель поиска
                }
            }

            if (AdminPanel != null)
            {
                if (user.Role == "Admin")
                {
                    AdminPanel.Visibility = Visibility.Visible;   // Только админ видит кнопки управления
                }
            }

            // Загружаем товары из базы данных
            LoadProducts();
        }

        /// <summary>
        /// Загрузка товаров из базы данных
        /// </summary>
        private void LoadProducts()
        {
            try
            {
                // Создаем пустой список для товаров
                var list = new List<ProductDisplay>();

                // SQL запрос для получения всех товаров с категориями и производителями
                string sql = "SELECT p.ProductID, p.ProductName, p.Description, p.Supplier, p.Price, p.Quantity, p.Discount, ISNULL(c.CategoryName, '') as CategoryName, ISNULL(m.ManufacturerName, '') as ManufacturerName FROM Products p LEFT JOIN Categories c ON p.CategoryID = c.CategoryID LEFT JOIN Manufacturers m ON p.ManufacturerID = m.ManufacturerID";

                // Открываем подключение к базе данных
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
                                // Создаем объект товара и заполняем его данными из БД
                                var product = new ProductDisplay
                                {
                                    ProductID = reader.GetInt32(0),           // Первое поле - ProductID
                                    ProductName = reader.GetString(1),        // Второе поле - ProductName
                                    Description = reader.IsDBNull(2) ? "" : reader.GetString(2),  // Если NULL - пустая строка
                                    Supplier = reader.IsDBNull(3) ? "" : reader.GetString(3),      // Если NULL - пустая строка
                                    Price = reader.GetDecimal(4),             // Четвертое поле - Price
                                    Quantity = reader.GetInt32(5),           // Пятое поле - Quantity
                                    Discount = reader.GetDecimal(6),         // Шестое поле - Discount
                                    CategoryName = reader.GetString(7),      // Седьмое поле - CategoryName
                                    ManufacturerName = reader.GetString(8)   // Восьмое поле - ManufacturerName
                                };

                                // Добавляем товар в список
                                list.Add(product);
                            }
                        }
                    }
                }

                // Сохраняем список всех товаров
                _allProducts = list;

                // Заполняем выпадающий список поставщиков для фильтрации
                var suppliers = list.Select(p => p.Supplier)
                                    .Where(s => !string.IsNullOrEmpty(s))
                                    .Distinct()
                                    .ToList();

                // Очищаем комбобокс
                if (cmbSupplier != null)
                {
                    cmbSupplier.Items.Clear();

                    // Добавляем пункт "Все" (сброс фильтра)
                    cmbSupplier.Items.Add("Все");

                    // Добавляем всех поставщиков
                    foreach (var s in suppliers)
                    {
                        cmbSupplier.Items.Add(s);
                    }

                    // Выбираем по умолчанию "Все"
                    cmbSupplier.SelectedIndex = 0;
                }

                // Применяем фильтры (поиск, сортировка и т.д.)
                ApplyFilters();
            }
            catch (Exception ex)
            {
                // Если произошла ошибка - показываем сообщение пользователю
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}",
                                "Ошибка",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Применение всех фильтров: поиск, фильтр по поставщику, сортировка
        /// </summary>
        private void ApplyFilters()
        {
            try
            {
                // Проверяем, загружены ли товары и существует ли DataGrid
                if (_allProducts == null || dgProducts == null)
                {
                    return;
                }

                // Проверяем, есть ли товары
                if (_allProducts.Count == 0)
                {
                    dgProducts.ItemsSource = new ObservableCollection<ProductDisplay>();
                    return;
                }

                // Создаем копию списка для фильтрации
                var filtered = _allProducts.AsEnumerable();

                // ========== 1. ПОИСК (по всем текстовым полям) ==========
                if (!string.IsNullOrEmpty(_search))
                {
                    filtered = filtered.Where(p =>
                        // Поиск по наименованию
                        (p.ProductName != null && p.ProductName.ToLower().Contains(_search)) ||
                        // Поиск по описанию
                        (p.Description != null && p.Description.ToLower().Contains(_search)) ||
                        // Поиск по категории
                        (p.CategoryName != null && p.CategoryName.ToLower().Contains(_search)) ||
                        // Поиск по производителю
                        (p.ManufacturerName != null && p.ManufacturerName.ToLower().Contains(_search)) ||
                        // Поиск по поставщику
                        (p.Supplier != null && p.Supplier.ToLower().Contains(_search))
                    );
                }

                // ========== 2. ФИЛЬТР ПО ПОСТАВЩИКУ ==========
                if (!string.IsNullOrEmpty(_filterSupplier) && _filterSupplier != "Все")
                {
                    filtered = filtered.Where(p => p.Supplier == _filterSupplier);
                }

                // ========== 3. СОРТИРОВКА ==========
                if (_sort == "asc")
                {
                    // Сортировка по возрастанию количества
                    filtered = filtered.OrderBy(p => p.Quantity);
                }
                else if (_sort == "desc")
                {
                    // Сортировка по убыванию количества
                    filtered = filtered.OrderByDescending(p => p.Quantity);
                }
                else
                {
                    // Сортировка по умолчанию - по ID
                    filtered = filtered.OrderBy(p => p.ProductID);
                }

                // ========== 4. ОБНОВЛЕНИЕ ТАБЛИЦЫ ==========
                // Преобразуем результат в ObservableCollection и показываем в DataGrid
                dgProducts.ItemsSource = new ObservableCollection<ProductDisplay>(filtered);
            }
            catch (Exception ex)
            {
                // В случае ошибки показываем пустой список
                System.Diagnostics.Debug.WriteLine($"Ошибка в ApplyFilters: {ex.Message}");
                if (dgProducts != null)
                {
                    dgProducts.ItemsSource = new ObservableCollection<ProductDisplay>();
                }
            }
        }

        /// <summary>
        /// Обработчик изменения текста в поле поиска
        /// </summary>
        private void SearchTextChanged(object sender, TextChangedEventArgs e)
        {
            // Получаем текст поиска и приводим к нижнему регистру
            if (txtSearch != null)
            {
                _search = txtSearch.Text?.ToLower() ?? "";
            }
            else
            {
                _search = "";
            }

            // Применяем фильтры
            ApplyFilters();
        }

        /// <summary>
        /// Обработчик изменения выбора в комбобоксе сортировки
        /// </summary>
        private void SortSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Защита от вызова до полной инициализации страницы
            if (cmbSort == null || cmbSort.SelectedItem == null)
            {
                return;
            }

            // Получаем выбранный элемент
            var item = cmbSort.SelectedItem as ComboBoxItem;

            if (item != null && item.Content != null)
            {
                // Получаем текст выбранного пункта
                string content = item.Content.ToString();

                // Определяем тип сортировки
                if (content == "По количеству ↑")
                {
                    _sort = "asc";    // По возрастанию
                }
                else if (content == "По количеству ↓")
                {
                    _sort = "desc";   // По убыванию
                }
                else
                {
                    _sort = "default"; // По умолчанию
                }

                // Применяем фильтры
                ApplyFilters();
            }
        }

        /// <summary>
        /// Обработчик изменения выбора в комбобоксе поставщика
        /// </summary>
        private void SupplierFilterChanged(object sender, SelectionChangedEventArgs e)
        {
            // Защита от вызова до полной инициализации страницы
            if (cmbSupplier == null || cmbSupplier.SelectedItem == null)
            {
                return;
            }

            // Получаем выбранного поставщика
            _filterSupplier = cmbSupplier.SelectedItem.ToString() ?? "";

            // Применяем фильтры
            ApplyFilters();
        }

        /// <summary>
        /// Обработчик кнопки "Добавить товар"
        /// </summary>
        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (_mainWindow != null)
            {
                _mainWindow.NavigateTo(new ProductEditPage(_mainWindow, _user, null));
            }
        }

        /// <summary>
        /// Обработчик кнопки "Заказы"
        /// </summary>
        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            if (_mainWindow != null)
            {
                _mainWindow.NavigateTo(new OrderListPage(_mainWindow, _user));
            }
        }

        /// <summary>
        /// Обработчик кнопки "Выйти"
        /// </summary>
        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (_mainWindow != null)
            {
                _mainWindow.NavigateTo(new LoginPage(_mainWindow));
            }
        }
    }

    /// <summary>
    /// Модель для отображения товара в DataGrid
    /// </summary>
    public class ProductDisplay
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        public string ManufacturerName { get; set; }
        public string Supplier { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal Discount { get; set; }

        /// <summary>
        /// Итоговая цена со скидкой
        /// </summary>
        public decimal FinalPrice => Price * (1 - Discount / 100);

        /// <summary>
        /// Скидка больше 15% (для подсветки)
        /// </summary>
        public bool HasHighDiscount => Discount > 15;

        /// <summary>
        /// Товара нет на складе (для подсветки)
        /// </summary>
        public bool IsOutOfStock => Quantity == 0;
    }
}