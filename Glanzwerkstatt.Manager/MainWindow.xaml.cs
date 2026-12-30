using System.Windows;
using System.ComponentModel;
using System.Windows.Threading;

namespace Glanzwerkstatt.Manager;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        InitializeComponent();
    }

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
        if (Content is Dashboard dashboard && dashboard.Editor.ConfirmLeave())
            ShowView(Login, Email);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (Content is Dashboard dashboard && !dashboard.Editor.ConfirmLeave()) e.Cancel = true;
        base.OnClosing(e);
    }

    private void ShowView(FrameworkElement view, UIElement initialFocus)
    {
        Content = view;
        Dispatcher.InvokeAsync(() => initialFocus.Focus(), DispatcherPriority.Loaded);
    }
}
