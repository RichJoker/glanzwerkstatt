using System.Windows;
using System.Windows.Threading;

namespace Glanzwerkstatt.Manager;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void OpenDashboard(object sender, RoutedEventArgs e)
    {
        Email.Clear();
        Password.Clear();
        var dashboard = new Dashboard();
        dashboard.SignOut.Click += ReturnToLogin;
        ShowView(dashboard, dashboard.Overview);
    }

    private void ReturnToLogin(object sender, RoutedEventArgs e)
    {
        ShowView(Login, Email);
    }

    private void ShowView(FrameworkElement view, UIElement initialFocus)
    {
        Content = view;
        Dispatcher.InvokeAsync(() => initialFocus.Focus(), DispatcherPriority.Loaded);
    }
}
