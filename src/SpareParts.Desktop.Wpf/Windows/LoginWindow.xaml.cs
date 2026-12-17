using SpareParts.Desktop.Wpf.ViewModels;
using System.Windows;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf
{
    public partial class LoginWindow : Window
    {
        private readonly LoginViewModel _vm;
        private readonly IMainWindowFactory _mainWindowFactory;

        public LoginWindow(LoginViewModel vm, IMainWindowFactory mainWindowFactory)
        {
            InitializeComponent();
            FitToScreen();
            _vm = vm;
            _mainWindowFactory = mainWindowFactory;
            DataContext = _vm;

            _vm.LoginSucceeded += _ =>
            {
                var mainWindow = _mainWindowFactory.Create();
                System.Windows.Application.Current.MainWindow = mainWindow;
                mainWindow.Show();
                Close();
            };

            Loaded += (_, _) => UsernameBox.Focus();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
            => _vm.LoginCommand.Execute(PasswordBox.Password);

        private void Field_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                _vm.LoginCommand.Execute(PasswordBox.Password);
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
            => WindowState = WindowState.Minimized;

        // X button: borderless window — Close() alone won't kill the process.
        // Application.Current.Shutdown() is the correct call.
        private void CloseButton_Click(object sender, RoutedEventArgs e)
            => System.Windows.Application.Current.Shutdown();

        // The picture is drawn for 1280 x 780. On a smaller screen the whole window shrinks in proportion.
        private void FitToScreen()
        {
            var screen = SystemParameters.WorkArea;
            var scale = System.Math.Min(1, System.Math.Min((screen.Width - 24) / Width, (screen.Height - 24) / Height));
            Width *= scale;
            Height *= scale;
        }

        private void DragBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }
    }
}
