using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using ShoeStoreApp.Models;
using ShoeStoreApp.Services;

namespace ShoeStoreApp.Pages
{
    /// <summary>
    /// Страница добавления/редактирования заказа
    /// Доступна только администратору
    /// </summary>
    public partial class OrderEditPage : Page
    {
        // Приватные поля класса
        private readonly MainWindow _mainWindow;           // Ссылка на главное окно для навигации
        private readonly DatabaseService _db;              // Сервис для работы с БД
        private readonly User _user;                       // Текущий пользователь (администратор)
        private readonly int? _orderId;                    // ID заказа (null = новый, есть = редактирование)
        private List<OrderStatus> _statuses;               // Список статусов заказов

        /// <summary>
        /// Конструктор страницы
        /// </summary>
        /// <param name="mainWindow">Главное окно</param>
        /// <param name="user">Текущий пользователь (администратор)</param>
        /// <param name="orderId">ID заказа (null = новый заказ, число = редактирование)</param>
        public OrderEditPage(MainWindow mainWindow, User user, int? orderId)
        {
            // Инициализация компонентов страницы (из XAML)
            InitializeComponent();

            // Сохраняем переданные параметры
            _mainWindow = mainWindow;
            _db = new DatabaseService();
            _user = user;
            _orderId = orderId;

            // Загружаем список статусов из БД
            LoadStatuses();

            // Если передан ID заказа - загружаем его данные для редактирования
            if (orderId.HasValue)  // HasValue = true если orderId не null
            {
                LoadOrder(orderId.Value);  // Загружаем данные заказа
            }
            else
            {
                // Если это новый заказ - устанавливаем значения по умолчанию
                SetDefaultValues();
            }
        }

        /// <summary>
        /// Загрузка статусов заказов из базы данных
        /// Заполняет выпадающий список cmbStatus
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

            // Привязываем список статусов к ComboBox
            cmbStatus.ItemsSource = _statuses;
            cmbStatus.DisplayMemberPath = "StatusName";      // Что показывать пользователю
            cmbStatus.SelectedValuePath = "StatusID";        // Что хранить как значение
        }

        /// <summary>
        /// Установка значений по умолчанию для нового заказа
        /// </summary>
        private void SetDefaultValues()
        {
            // Дата заказа - сегодняшний день
            dpOrderDate.SelectedDate = DateTime.Today;

            // Генерируем уникальный номер заказа
            txtOrderNumber.Text = GenerateOrderNumber();

            // Выбираем первый статус (обычно "Новый")
            if (cmbStatus.Items.Count > 0)
            {
                cmbStatus.SelectedIndex = 0;
            }
        }

        /// <summary>
        /// Генерация уникального номера заказа
        /// Формат: ORD-YYYYMMDDHHMMSS
        /// Пример: ORD-20240324153045
        /// </summary>
        /// <returns>Уникальный номер заказа</returns>
        private string GenerateOrderNumber()
        {
            // yyyyMMddHHmmss - год, месяц, день, час, минута, секунда
            return $"ORD-{DateTime.Now:yyyyMMddHHmmss}";
        }

        /// <summary>
        /// Загрузка данных заказа для редактирования
        /// </summary>
        /// <param name="orderId">ID заказа для загрузки</param>
        private void LoadOrder(int orderId)
        {
            // SQL запрос для получения заказа по ID
            string sql = @"
                SELECT OrderID, OrderNumber, StatusID, PickupAddress, OrderDate, IssueDate
                FROM Orders WHERE OrderID = @OrderID";

            // Открываем подключение к БД
            using (var conn = _db.GetConnection())
            {
                conn.Open();  // Открываем соединение

                // Создаем команду с параметром
                using (var cmd = new SqlCommand(sql, conn))
                {
                    // Добавляем параметр @OrderID со значением orderId
                    cmd.Parameters.AddWithValue("@OrderID", orderId);

                    // Выполняем запрос и получаем результат
                    using (var reader = cmd.ExecuteReader())
                    {
                        // Если данные найдены (Read() вернул true)
                        if (reader.Read())
                        {
                            // Заполняем поля формы данными из БД
                            txtID.Text = reader.GetInt32(0).ToString();           // OrderID
                            txtOrderNumber.Text = reader.GetString(1);            // OrderNumber
                            cmbStatus.SelectedValue = reader.GetInt32(2);         // StatusID
                            txtAddress.Text = reader.IsDBNull(3) ? "" : reader.GetString(3);  // PickupAddress (может быть NULL)
                            dpOrderDate.SelectedDate = reader.GetDateTime(4);      // OrderDate

                            // IssueDate может быть NULL
                            if (!reader.IsDBNull(5))
                            {
                                dpIssueDate.SelectedDate = reader.GetDateTime(5);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Обработчик кнопки "Сохранить"
        /// Проверяет данные и сохраняет заказ в БД
        /// </summary>
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            // ========== 1. ПРОВЕРКА ОБЯЗАТЕЛЬНЫХ ПОЛЕЙ ==========

            // Проверка номера заказа
            if (string.IsNullOrWhiteSpace(txtOrderNumber.Text))
            {
                txtError.Text = "Введите номер заказа!";
                return;
            }

            // Проверка статуса заказа
            if (cmbStatus.SelectedValue == null)
            {
                txtError.Text = "Выберите статус заказа!";
                return;
            }

            // Проверка адреса пункта выдачи
            if (string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                txtError.Text = "Введите адрес пункта выдачи!";
                return;
            }

            // Проверка даты заказа
            if (!dpOrderDate.SelectedDate.HasValue)
            {
                txtError.Text = "Выберите дату заказа!";
                return;
            }

            // ========== 2. СОХРАНЕНИЕ В БАЗУ ДАННЫХ ==========

            try
            {
                if (_orderId.HasValue)
                {
                    // Редактирование существующего заказа
                    UpdateOrder();
                }
                else
                {
                    // Добавление нового заказа
                    InsertOrder();
                }

                // После успешного сохранения - возвращаемся к списку заказов
                _mainWindow.NavigateTo(new OrderListPage(_mainWindow, _user));
            }
            catch (Exception ex)
            {
                // Показываем ошибку пользователю
                txtError.Text = $"Ошибка сохранения: {ex.Message}";
            }
        }

        /// <summary>
        /// Обновление существующего заказа в базе данных
        /// </summary>
        private void UpdateOrder()
        {
            // SQL запрос на обновление заказа
            string sql = @"
                UPDATE Orders SET 
                    OrderNumber = @OrderNumber,
                    StatusID = @StatusID,
                    PickupAddress = @PickupAddress,
                    OrderDate = @OrderDate,
                    IssueDate = @IssueDate
                WHERE OrderID = @OrderID";

            // Открываем подключение к БД
            using (var conn = _db.GetConnection())
            {
                conn.Open();  // Открываем соединение

                // Создаем команду с параметрами
                using (var cmd = new SqlCommand(sql, conn))
                {
                    // Добавляем параметры (защита от SQL инъекций)
                    cmd.Parameters.AddWithValue("@OrderID", int.Parse(txtID.Text));
                    cmd.Parameters.AddWithValue("@OrderNumber", txtOrderNumber.Text);
                    cmd.Parameters.AddWithValue("@StatusID", (int)cmbStatus.SelectedValue);
                    cmd.Parameters.AddWithValue("@PickupAddress", txtAddress.Text);
                    cmd.Parameters.AddWithValue("@OrderDate", dpOrderDate.SelectedDate.Value);

                    // IssueDate может быть NULL, если не выбрана
                    cmd.Parameters.AddWithValue("@IssueDate", dpIssueDate.SelectedDate.HasValue ?
                                                (object)dpIssueDate.SelectedDate.Value : DBNull.Value);

                    // Выполняем запрос
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Добавление нового заказа в базу данных
        /// </summary>
        private void InsertOrder()
        {
            // SQL запрос на вставку нового заказа
            string sql = @"
                INSERT INTO Orders (OrderNumber, UserID, StatusID, PickupAddress, OrderDate, IssueDate)
                VALUES (@OrderNumber, @UserID, @StatusID, @PickupAddress, @OrderDate, @IssueDate)";

            // Открываем подключение к БД
            using (var conn = _db.GetConnection())
            {
                conn.Open();  // Открываем соединение

                // Создаем команду с параметрами
                using (var cmd = new SqlCommand(sql, conn))
                {
                    // Добавляем параметры
                    cmd.Parameters.AddWithValue("@OrderNumber", txtOrderNumber.Text);
                    cmd.Parameters.AddWithValue("@UserID", _user.UserID);  // Текущий пользователь
                    cmd.Parameters.AddWithValue("@StatusID", (int)cmbStatus.SelectedValue);
                    cmd.Parameters.AddWithValue("@PickupAddress", txtAddress.Text);
                    cmd.Parameters.AddWithValue("@OrderDate", dpOrderDate.SelectedDate.Value);

                    // IssueDate может быть NULL, если не выбрана
                    cmd.Parameters.AddWithValue("@IssueDate", dpIssueDate.SelectedDate.HasValue ?
                                                (object)dpIssueDate.SelectedDate.Value : DBNull.Value);

                    // Выполняем запрос
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Обработчик кнопки "Назад"
        /// Возвращает на страницу списка заказов без сохранения
        /// </summary>
        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _mainWindow.NavigateTo(new OrderListPage(_mainWindow, _user));
        }
    }
}