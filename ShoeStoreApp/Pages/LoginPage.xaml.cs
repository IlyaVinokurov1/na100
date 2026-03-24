using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using ShoeStoreApp.Models;
using ShoeStoreApp.Services;

namespace ShoeStoreApp.Pages
{
    /// <summary>
    /// Страница авторизации пользователя
    /// Первая страница, которую видит пользователь
    /// </summary>
    public partial class LoginPage : Page
    {
        // Приватные поля класса
        private readonly MainWindow _mainWindow;     // Ссылка на главное окно для навигации
        private readonly DatabaseService _dbService; // Сервис для работы с БД

        /// <summary>
        /// Конструктор страницы
        /// </summary>
        /// <param name="mainWindow">Главное окно</param>
        public LoginPage(MainWindow mainWindow)
        {
            // Инициализация компонентов страницы (из XAML)
            InitializeComponent();

            // Сохраняем переданные параметры
            _mainWindow = mainWindow;
            _dbService = new DatabaseService();
        }

        /// <summary>
        /// Обработчик кнопки "Войти"
        /// Проверяет логин и пароль в базе данных
        /// </summary>
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            // Получаем логин и пароль из полей ввода
            // Trim() - удаляет пробелы в начале и конце
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Password;  // PasswordBox использует свойство Password

            // Проверка на пустые поля
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                txtError.Text = "Введите логин и пароль!";
                return;  // Выходим, не продолжаем
            }

            try
            {
                // Пытаемся аутентифицировать пользователя
                User user = AuthenticateUser(login, password);

                if (user != null)
                {
                    // Успешный вход - очищаем сообщение об ошибке
                    txtError.Text = "";

                    // Переходим на страницу списка товаров
                    _mainWindow.NavigateTo(new ProductListPage(_mainWindow, user));
                }
                else
                {
                    // Неверные учетные данные
                    txtError.Text = "Неверный логин или пароль!";
                }
            }
            catch (Exception ex)
            {
                // Ошибка подключения к базе данных
                txtError.Text = $"Ошибка БД: {ex.Message}";
            }
        }

        /// <summary>
        /// Аутентификация пользователя в базе данных
        /// </summary>
        /// <param name="login">Логин пользователя</param>
        /// <param name="password">Пароль пользователя</param>
        /// <returns>Объект User если найден, иначе null</returns>
        private User AuthenticateUser(string login, string password)
        {
            User user = null;

            // SQL запрос на поиск пользователя по логину и паролю
            // Берем только нужные поля (без пароля в ответе)
            string query = "SELECT UserID, Login, FullName, Role FROM Users WHERE Login = @Login AND Password = @Password";

            // Открываем подключение к БД
            using (SqlConnection conn = _dbService.GetConnection())
            {
                conn.Open();  // Открываем соединение

                // Создаем команду с параметрами (защита от SQL инъекций)
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    // Добавляем параметры
                    cmd.Parameters.AddWithValue("@Login", login);
                    cmd.Parameters.AddWithValue("@Password", password);

                    // Выполняем запрос и получаем результат
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        // Если пользователь найден (Read() вернул true)
                        if (reader.Read())
                        {
                            // Создаем объект User и заполняем данными из БД
                            user = new User
                            {
                                UserID = reader.GetInt32(0),     // Первое поле - UserID
                                Login = reader.GetString(1),     // Второе поле - Login
                                FullName = reader.GetString(2),  // Третье поле - FullName
                                Role = reader.GetString(3)       // Четвертое поле - Role
                            };
                        }
                    }
                }
            }

            return user;  // Вернет null, если пользователь не найден
        }

        /// <summary>
        /// Обработчик кнопки "Продолжить как гость"
        /// Создает гостевого пользователя без регистрации
        /// </summary>
        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            // Создаем гостевого пользователя
            // UserID = 0 (нет в БД)
            // Роль = "Guest" (только просмотр)
            User guest = new User
            {
                UserID = 0,
                Login = "guest",
                FullName = "Гость",
                Role = "Guest"
            };

            // Переходим на страницу списка товаров
            _mainWindow.NavigateTo(new ProductListPage(_mainWindow, guest));
        }
    }
}