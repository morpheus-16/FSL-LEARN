using System.Windows;

namespace FSLearnUI
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            NavigateToLogin();
        }

        public void NavigateToLogin()
        {
            ViewContainer.Content = new LoginView();
        }

        public void NavigateToRegister()
        {
            ViewContainer.Content = new RegisterView();
        }

        public void NavigateToDashboard(UserData user)
        {
            ViewContainer.Content = new DashboardView(user);
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (ViewContainer.Content is System.Windows.FrameworkElement element)
            {
                element.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
            }
        }
    }
}
