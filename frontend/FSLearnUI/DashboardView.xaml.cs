using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FSLearnUI
{
    public partial class DashboardView : UserControl
    {
        private UserData currentUser;
        private SignToSpeechView signToSpeechViewInstance;

        // Active nav button tracking
        private Button activeNavButton;
        private static readonly SolidColorBrush ActiveBg = new SolidColorBrush(Color.FromRgb(0xBF, 0xDB, 0xFE)); // Soft Light Blue
        private static readonly SolidColorBrush InactiveBg = new SolidColorBrush(Colors.Transparent);

        public DashboardView(UserData user)
        {
            InitializeComponent();
            currentUser = user;

            UserNameLabel.Text = user.username;
            RoleLabel.Text = user.role.ToUpper();

            // Default to Learn FSL view
            var learnView = new LearnFSLView();
            learnView.OnStartLesson = (moduleName, targetSign) =>
            {
                if (signToSpeechViewInstance == null)
                {
                    signToSpeechViewInstance = new SignToSpeechView();
                }
                NavigateToSignToSpeechPractice(signToSpeechViewInstance, moduleName, new System.Collections.Generic.List<string> { targetSign });
            };
            NavigateTo(NavLearnBtn, learnView);
        }

        private void NavigateTo(Button btn, UIElement view)
        {
            // Reset previously active button
            if (activeNavButton != null)
            {
                activeNavButton.Background = InactiveBg;
                SetNavButtonTextColor(activeNavButton, "#64748B"); // Muted slate text
            }

            // Highlight new button
            activeNavButton = btn;
            btn.Background = ActiveBg;
            SetNavButtonTextColor(btn, "#1E40AF"); // Premium dark blue active text

            ContentArea.Content = view;
        }

        private void SetNavButtonTextColor(Button btn, string hexColor)
        {
            if (btn.Content is StackPanel panel)
            {
                foreach (var child in panel.Children)
                {
                    if (child is TextBlock tb && tb.Text != null && tb.Text.Length > 2)
                    {
                        tb.Foreground = (SolidColorBrush)new BrushConverter().ConvertFrom(hexColor);
                    }
                }
            }
        }

        private void NavLearnBtn_Click(object sender, RoutedEventArgs e)
        {
            var learnView = new LearnFSLView();
            learnView.OnStartLesson = (moduleName, targetSign) =>
            {
                if (signToSpeechViewInstance == null)
                {
                    signToSpeechViewInstance = new SignToSpeechView();
                }
                NavigateToSignToSpeechPractice(signToSpeechViewInstance, moduleName, new System.Collections.Generic.List<string> { targetSign });
            };
            NavigateTo(NavLearnBtn, learnView);
        }

        private void NavClassroomBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo(NavClassroomBtn, new ClassroomPortalView(currentUser));
        }

        private void NavSignBtn_Click(object sender, RoutedEventArgs e)
        {
            if (signToSpeechViewInstance == null)
            {
                signToSpeechViewInstance = new SignToSpeechView();
            }
            NavigateTo(NavSignBtn, signToSpeechViewInstance);
        }

        private void NavProgressBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo(NavProgressBtn, new StudentProgressView(currentUser));
        }

        private void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            // Disconnect camera stream if active
            signToSpeechViewInstance?.Disconnect();
            signToSpeechViewInstance = null;

            var parentWindow = Window.GetWindow(this) as MainWindow;
            parentWindow?.NavigateToLogin();
        }

        private void UserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            signToSpeechViewInstance?.Disconnect();
        }
        /// <summary>
        /// Navigates to the Sign-to-Speech view in practice mode with a specific module.
        /// Called from ClassroomPortalView's "Continue Practice" button.
        /// </summary>
        public void NavigateToSignToSpeechPractice(SignToSpeechView practiceView, string moduleName, System.Collections.Generic.List<string> targetSigns)
        {
            // Disconnect the old Sign-to-Speech instance if running
            signToSpeechViewInstance?.Disconnect();
            signToSpeechViewInstance = practiceView;

            // Show the practice banner with target signs
            practiceView.StartPracticeMode(moduleName, targetSigns);

            // Navigate to it, highlighting the Sign-to-Speech nav button
            NavigateTo(NavSignBtn, practiceView);
        }
    }
}
