using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FSLearnUI
{
    public partial class LoginView : UserControl
    {
        private JavaScriptSerializer jsonSerializer;

        public LoginView()
        {
            InitializeComponent();
            jsonSerializer = new JavaScriptSerializer();
        }

        private void UsernameInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            UsernamePlaceholder.Visibility = string.IsNullOrEmpty(UsernameInput.Text) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordInput.Password) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoginBtn_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameInput.Text.Trim();
            string password = PasswordInput.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ErrorLabel.Text = "Please fill in all fields.";
                return;
            }

            try
            {
                string usersPath = FindUsersJsonPath();
                if (!File.Exists(usersPath))
                {
                    ErrorLabel.Text = "Database file users.json not found.";
                    return;
                }

                string json = File.ReadAllText(usersPath);
                List<UserData> users = jsonSerializer.Deserialize<List<UserData>>(json);

                UserData matchedUser = users.Find(u => u.username.Equals(username, StringComparison.OrdinalIgnoreCase) || 
                                                       u.email.Equals(username, StringComparison.OrdinalIgnoreCase));

                if (matchedUser != null && matchedUser.password == password)
                {
                    ErrorLabel.Foreground = System.Windows.Media.Brushes.LightGreen;
                    ErrorLabel.Text = "✅ Login successful! Redirecting...";

                    var parentWindow = Window.GetWindow(this) as MainWindow;
                    if (parentWindow != null)
                    {
                        parentWindow.NavigateToDashboard(matchedUser);
                    }
                }
                else
                {
                    ErrorLabel.Foreground = System.Windows.Media.Brushes.Tomato;
                    ErrorLabel.Text = "Invalid username or password.";
                }
            }
            catch (Exception ex)
            {
                ErrorLabel.Foreground = System.Windows.Media.Brushes.Tomato;
                ErrorLabel.Text = $"System Error: {ex.Message}";
            }
        }

        private void SignUpLink_Click(object sender, MouseButtonEventArgs e)
        {
            var parentWindow = Window.GetWindow(this) as MainWindow;
            if (parentWindow != null)
            {
                parentWindow.NavigateToRegister();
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
    }
}
