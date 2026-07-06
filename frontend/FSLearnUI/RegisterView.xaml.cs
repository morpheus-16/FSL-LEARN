using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FSLearnUI
{
    public partial class RegisterView : UserControl
    {
        private JavaScriptSerializer jsonSerializer;

        public RegisterView()
        {
            InitializeComponent();
            jsonSerializer = new JavaScriptSerializer();
        }

        private void UsernameInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            UsernamePlaceholder.Visibility = string.IsNullOrEmpty(UsernameInput.Text) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void EmailInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            EmailPlaceholder.Visibility = string.IsNullOrEmpty(EmailInput.Text) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordInput.Password) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ConfirmInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ConfirmPlaceholder.Visibility = string.IsNullOrEmpty(ConfirmInput.Password) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RegisterBtn_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameInput.Text.Trim();
            string email = EmailInput.Text.Trim();
            string password = PasswordInput.Password;
            string confirm = ConfirmInput.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirm))
            {
                ErrorLabel.Text = "Please fill in all fields.";
                return;
            }

            if (username.Length < 3)
            {
                ErrorLabel.Text = "Username must be at least 3 characters.";
                return;
            }

            if (!email.Contains("@") || !email.Contains("."))
            {
                ErrorLabel.Text = "Please enter a valid email address.";
                return;
            }

            if (password.Length < 6)
            {
                ErrorLabel.Text = "Password must be at least 6 characters.";
                return;
            }

            if (password != confirm)
            {
                ErrorLabel.Text = "Passwords do not match.";
                return;
            }

            try
            {
                string usersPath = FindUsersJsonPath();
                List<UserData> users = new List<UserData>();

                if (File.Exists(usersPath))
                {
                    string json = File.ReadAllText(usersPath);
                    users = jsonSerializer.Deserialize<List<UserData>>(json) ?? new List<UserData>();
                }

                if (users.Exists(u => u.username.Equals(username, StringComparison.OrdinalIgnoreCase)))
                {
                    ErrorLabel.Text = "Username is already taken.";
                    return;
                }
                if (users.Exists(u => u.email.Equals(email, StringComparison.OrdinalIgnoreCase)))
                {
                    ErrorLabel.Text = "Email address is already registered.";
                    return;
                }

                int newId = 1;
                foreach (var user in users)
                {
                    if (user.id >= newId)
                        newId = user.id + 1;
                }

                UserData newUser = new UserData
                {
                    id = newId,
                    username = username,
                    password = password,
                    email = email,
                    created_at = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"),
                    last_login = ""
                };

                users.Add(newUser);

                string outputJson = jsonSerializer.Serialize(users);
                File.WriteAllText(usersPath, FormatJsonString(outputJson));

                ErrorLabel.Foreground = System.Windows.Media.Brushes.LightGreen;
                ErrorLabel.Text = "✅ Account created successfully! Redirecting...";

                var timer = new System.Windows.Threading.DispatcherTimer();
                timer.Interval = TimeSpan.FromMilliseconds(1500);
                timer.Tick += (s, ev) =>
                {
                    timer.Stop();
                    NavigateToLogin();
                };
                timer.Start();
            }
            catch (Exception ex)
            {
                ErrorLabel.Foreground = System.Windows.Media.Brushes.Tomato;
                ErrorLabel.Text = $"Registration Error: {ex.Message}";
            }
        }

        private void SignInLink_Click(object sender, MouseButtonEventArgs e)
        {
            NavigateToLogin();
        }

        private void NavigateToLogin()
        {
            var parentWindow = Window.GetWindow(this) as MainWindow;
            if (parentWindow != null)
            {
                parentWindow.NavigateToLogin();
            }
        }

        private string FindUsersJsonPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] paths = new string[]
            {
                Path.Combine(baseDir, "data", "users.json"),
                Path.Combine(baseDir, "..", "data", "users.json"),
                Path.Combine(baseDir, "..", "..", "data", "users.json"),
                Path.Combine(baseDir, "..", "..", "..", "data", "users.json"),
                Path.Combine(baseDir, "..", "..", "..", "..", "backend", "data", "users.json"),
                @"C:\Users\dexte\Documents\GitHub\FSLearn\backend\data\users.json"
            };

            foreach (var path in paths)
            {
                if (File.Exists(path))
                    return Path.GetFullPath(path);
            }
            return paths[0]; // fallback
        }

        private string FormatJsonString(string json)
        {
            try
            {
                var parsedJson = jsonSerializer.Deserialize<object>(json);
                return jsonSerializer.Serialize(parsedJson);
            }
            catch
            {
                return json;
            }
        }
    }
}
