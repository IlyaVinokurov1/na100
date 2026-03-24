using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using ShoeStoreApp.Models;
using ShoeStoreApp.Services;

namespace ShoeStoreApp.Pages
{
    /// <summary>
    /// Страница со списком заказов
    /// Доступна для менеджера и администратора
    /// </summary>
    public partial class OrderListPage : Page
    {
        // Приватные поля класса
        private readonly MainWindow _mainWindow;           // Ссылка на главное окно для навигации
        private readonly DatabaseService _db;              // Сервис для работы с БД
        private readonly User _user;                       // Текущий пользователь
        private List<OrderDisplay> _allOrders;             // Список всех заказов из БД
        private List<OrderStatus> _statuses;               // Список всех статусов из БД
        private string _selectedStatus = "";               // Выбранный статус для фильтрации

        /// <summary>
        /// Конструктор страницы
        /// </summary>
        /// <param name="mainWindow">Главное окно</param>
        /// <param name="user">Текущий пользователь</param>
        public OrderListPage(MainWindow mainWindow, User user)
        {
            // Инициализация компонентов страницы (из XAML)
            InitializeComponent();

            // Сохраняем переданные параметры
            _mainWindow = mainWindow;
            _db = new DatabaseService();
            _user = user;

            // ========== НАСТРОЙКА ИНТЕРФЕЙСА ПО РОЛИ ==========

            // Администратор видит панель фильтрации и кнопки управления
            if (_user.Role == "Admin")
            {
                FilterPanel.Visibility = Visibility.Visible;   // Панель фильтрации
                AdminButtons.Visibility = Visibility.Visible;  // Кнопки управления
            }
            // Менеджер видит только панель фильтрации (без кнопок управления)
            else if (_user.Role == "Manager")
            {
                FilterPanel.Visibility = Visibility.Visible;   // Только панель фильтрации
            }
            // Гость и Клиент не видят страницу заказов вообще (доступ запрещен)

            // Загружаем статусы и заказы
            LoadStatuses();    // Загружаем список статусов для фильтрации
            LoadOrders();      // Загружаем список заказов из БД
        }

        /// <summary>
        /// Загрузка статусов заказов из базы данных
        /// Используется для фильтрации по статусу
        /// </summary>
        private void LoadStatuses()
        {
            // Создаем пустой список для статусов
            _statuses = new List<OrderStatus>();

            // SQL запрос для получения всех статусов
            string sql = "SELECT StatusID, StatusName FROM OrderStatuses";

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
                            // Создаем объект OrderStatus и добавляем в список
                            _statuses.Add(new OrderStatus
                            {
                                StatusID = reader.GetInt32(0),   // Первое поле - StatusID
                                StatusName = reader.GetString(1)  // Второе поле - StatusName
                            });
                        }
                    }
                }
            }

            // Заполняем выпадающий список для фильтрации
            cmbStatus.Items.Clear();                     // Очищаем список
            cmbStatus.Items.Add("Все статусы");          // Добавляем пункт "Все" (сброс фильтра)

            // Добавляем все статусы из БД
            foreach (var s in _statuses)
            {
                cmbStatus.Items.Add(s.StatusName);
            }

            // Выбираем по умолчанию "Все статусы"
            cmbStatus.SelectedIndex = 0;
        }

        /// <summary>
        /// Загрузка заказов из базы данных
        /// </summary>
        /// <summary>
        /// Загрузка заказов из базы данных
        /// </summary>
        private void LoadOrders()
        {
            // Создаем пустой список для заказов
            var orders = new List<OrderDisplay>();

            // SQL запрос для получения всех заказов с данными пользователей и статусов
            // ВАЖНО: SQL запрос должен быть в кавычках как ОДНА СТРОКА!
            string sql = "SELECT o.OrderID, o.OrderNumber, o.PickupAddress, o.OrderDate, o.IssueDate, ISNULL(u.FullName, '') as UserName, ISNULL(s.StatusName, '') as StatusName FROM Orders o LEFT JOIN Users u ON o.UserID = u.UserID LEFT JOIN OrderStatuses s ON o.StatusID = s.StatusID ORDER BY o.OrderDate DESC";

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
                            // Создаем объект OrderDisplay и заполняем его данными из БД
                            orders.Add(new OrderDisplay
                            {
                                OrderID = reader.GetInt32(0),                       // Первое поле - OrderID
                                OrderNumber = reader.GetString(1),                  // Второе поле - OrderNumber
                                PickupAddress = reader.IsDBNull(2) ? "" : reader.GetString(2),  // Если NULL - пустая строка
                                OrderDate = reader.GetDateTime(3),                  // Четвертое поле - OrderDate
                                IssueDate = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4), // Если NULL - null
                                UserName = reader.GetString(5),                     // Пятое поле - UserName (ISNULL гарантирует не NULL)
                                StatusName = reader.GetString(6)                    // Шестое поле - StatusName (ISNULL гарантирует не NULL)
                            });
                        }
                    }
                }
            }

            // Сохраняем список всех заказов
            _allOrders = orders;

            // Применяем фильтр (если выбран какой-то статус)
            ApplyFilter();
        }

        /// <summary>
        /// Применение фильтра по статусу
        /// </summary>
        private void ApplyFilter()
        {
            // Защита от null
            if (_allOrders == null)
            {
                dgOrders.ItemsSource = new ObservableCollection<OrderDisplay>();
                return;
            }

            // Копируем список для фильтрации
            var filtered = _allOrders.AsEnumerable();

            // Если выбран конкретный статус (не "Все статусы")
            if (!string.IsNullOrEmpty(_selectedStatus) && _selectedStatus != "Все статусы")
            {
                // Оставляем только заказы с выбранным статусом
                filtered = filtered.Where(o => o.StatusName == _selectedStatus);
            }

            // Обновляем таблицу
            dgOrders.ItemsSource = new ObservableCollection<OrderDisplay>(filtered);
        }

        /// <summary>
        /// Обработчик изменения выбора статуса в комбобоксе
        /// Фильтрация в реальном времени
        /// </summary>
        private void StatusFilterChanged(object sender, SelectionChangedEventArgs e)
        {
            // Защита от вызова до инициализации
            if (cmbStatus == null || cmbStatus.SelectedItem == null) return;

            // Получаем выбранный статус
            _selectedStatus = cmbStatus.SelectedItem?.ToString() ?? "";

            // Применяем фильтр
            ApplyFilter();
        }

        /// <summary>
        /// Обработчик двойного клика по заказу
        /// Открывает редактирование (только для администратора)
        /// </summary>
        private void OrderDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Если пользователь - администратор и выбран заказ
            if (_user.Role == "Admin" && dgOrders.SelectedItem is OrderDisplay selected)
            {
                EditOrder(selected.OrderID);  // Открываем редактирование
            }
        }

        /// <summary>
        /// Обработчик кнопки "Добавить заказ"
        /// </summary>
        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            // Переход на страницу добавления заказа (orderId = null)
            _mainWindow.NavigateTo(new OrderEditPage(_mainWindow, _user, null));
        }

        /// <summary>
        /// Обработчик кнопки "Редактировать"
        /// </summary>
        private void EditOrderButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверяем, выбран ли заказ
            if (dgOrders.SelectedItem is OrderDisplay selected)
            {
                EditOrder(selected.OrderID);  // Открываем редактирование
            }
            else
            {
                // Если заказ не выбран - показываем предупреждение
                MessageBox.Show("Выберите заказ для редактирования",
                                "Внимание",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Открытие страницы редактирования заказа
        /// </summary>
        /// <param name="orderId">ID заказа для редактирования</param>
        private void EditOrder(int orderId)
        {
            _mainWindow.NavigateTo(new OrderEditPage(_mainWindow, _user, orderId));
        }

        /// <summary>
        /// Обработчик кнопки "Удалить заказ"
        /// </summary>
        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверяем, выбран ли заказ
            if (dgOrders.SelectedItem is not OrderDisplay selected)
            {
                MessageBox.Show("Выберите заказ для удаления",
                                "Внимание",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                return;
            }

            // Подтверждение удаления
            var result = MessageBox.Show($"Удалить заказ №{selected.OrderNumber}?",
                                         "Подтверждение",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning);

            // Если пользователь нажал "Нет" - выходим
            if (result != MessageBoxResult.Yes) return;

            try
            {
                // ========== 1. УДАЛЕНИЕ ПОЗИЦИЙ ЗАКАЗА ==========
                // Сначала удаляем все товары из заказа (OrderItems)
                string deleteItems = "DELETE FROM OrderItems WHERE OrderID = @OrderID";

                // ========== 2. УДАЛЕНИЕ САМОГО ЗАКАЗА ==========
                string deleteOrder = "DELETE FROM Orders WHERE OrderID = @OrderID";

                using (var conn = _db.GetConnection())
                {
                    conn.Open();  // Открываем соединение

                    // Удаляем позиции заказа
                    using (var cmd = new SqlCommand(deleteItems, conn))
                    {
                        cmd.Parameters.AddWithValue("@OrderID", selected.OrderID);
                        cmd.ExecuteNonQuery();  // Выполняем удаление позиций
                    }

                    // Удаляем сам заказ
                    using (var cmd = new SqlCommand(deleteOrder, conn))
                    {
                        cmd.Parameters.AddWithValue("@OrderID", selected.OrderID);
                        cmd.ExecuteNonQuery();  // Выполняем удаление заказа
                    }
                }

                // Перезагружаем список заказов
                LoadOrders();
            }
            catch (Exception ex)
            {
                // Показываем ошибку пользователю
                MessageBox.Show($"Ошибка удаления: {ex.Message}",
                                "Ошибка",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Обработчик кнопки "Назад"
        /// Возвращает на страницу списка товаров
        /// </summary>
        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _mainWindow.NavigateTo(new ProductListPage(_mainWindow, _user));
        }
    }

    /// <summary>
    /// Модель для отображения заказа в DataGrid
    /// Содержит только те поля, которые нужны для отображения
    /// </summary>
    public class OrderDisplay
    {
        public int OrderID { get; set; }           // ID заказа
        public string OrderNumber { get; set; }    // Номер заказа (артикул)
        public string UserName { get; set; }       // ФИО пользователя, оформившего заказ
        public string StatusName { get; set; }     // Название статуса заказа
        public string PickupAddress { get; set; }  // Адрес пункта выдачи
        public DateTime OrderDate { get; set; }    // Дата создания заказа
        public DateTime? IssueDate { get; set; }   // Дата выдачи заказа (может быть null)
    }
}