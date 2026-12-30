using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Glanzwerkstatt.Manager;

public partial class MainWindow : Window
{
    private readonly LocalLogin login;
    private readonly string directory;

    public MainWindow() : this(Draft.DefaultFolder) { }

    internal MainWindow(string directory)
    {
        this.directory = directory;
        login = new LocalLogin(directory);
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        InitializeComponent();
        RefreshLogin();
    }

    private void RefreshLogin()
    {
        LoginError.Visibility = Visibility.Collapsed;
        bool enabled;
        try { enabled = login.Enabled; }
        catch (Exception) { enabled = true; }
        LoginHint.Text = enabled
            ? "Verwende deine lokalen Zugangsdaten für diese App."
            : "Du kannst beide Felder leer lassen.";
        AutomationProperties.SetHelpText(SignIn, LoginHint.Text);
    }

    private void LayoutLogin(object sender, SizeChangedEventArgs e)
    {
        double width = e.NewSize.Width, height = e.NewSize.Height;
        bool compact = width < 790;
        Grid.SetRow(Cover, compact ? 0 : 1);
        Grid.SetColumn(Cover, compact ? 0 : 1);
        CoverColumn.Width = new GridLength(compact ? 0 : width < 1000 ? 1 : 1.21, GridUnitType.Star);
        CoverRow.Height = new GridLength(compact ? Math.Clamp(height - 518, 0, Math.Min(width * .53, 300)) : 0);
        Cover.Margin = compact ? new Thickness(14, 14, 14, 0) : new Thickness(0, 18, 18, 18);
        Signature.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        Signature.Margin = new Thickness(Math.Clamp(width * .04, 24, 58));
        Motto.FontSize = Math.Clamp(Math.Min(width * .065, height * .11), 44, 90);
        Motto.LineHeight = Motto.FontSize * .92;
        double padding = compact ? 25 : Math.Clamp(width * .053, 36, 82);
        LoginArea.Margin = new Thickness(padding, compact ? 23 : 42, padding, compact ? 12 : 32);
        LoginBrand.Width = compact ? 182 : 211;
        Welcome.FontSize = compact ? 29 : 35;
        LoginHint.Margin = new Thickness(0, 8, 0, compact ? 20 : 32);
    }

    private void OpenDashboard(object sender, RoutedEventArgs e)
    {
        RefreshLogin();
        try
        {
            if (login.Enabled && !login.Verify(Email.Text, Password.Password))
            {
                LoginError.Text = "E-Mail-Adresse oder Passwort ist falsch.";
                LoginError.Visibility = Visibility.Visible;
                Password.Focus();
                return;
            }
        }
        catch (Exception)
        {
            LoginError.Text = "Die lokale Anmeldung konnte nicht gelesen werden. Bitte prüfe die Datei „Anmeldung.json“ im Windows-Benutzerprofil.";
            LoginError.Visibility = Visibility.Visible;
            return;
        }
        finally { Password.Clear(); }

        Email.Clear();
        var dashboard = new Dashboard();
        if (directory != Draft.DefaultFolder && !dashboard.Editor.LoadDraft(directory)) return;
        dashboard.SignOut.Click += ReturnToLogin;
        ShowView(dashboard, dashboard.Overview);
    }

    private void ReturnToLogin(object sender, RoutedEventArgs e)
    {
        if (Content is not Dashboard dashboard || !dashboard.Editor.ConfirmLeave()) return;
        RefreshLogin();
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
