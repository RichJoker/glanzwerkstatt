using System;
using System.ComponentModel;
using System.Threading.Tasks;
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
        _ = RefreshLogin();
    }

    private async Task<bool?> RefreshLogin()
    {
        SignIn.IsEnabled = false;
        LoginHint.Text = "Die lokale Anmeldung wird vorbereitet …";
        LoginError.Visibility = Visibility.Collapsed;
        bool enabled;
        try { enabled = await Task.Run(() => login.Enabled); }
        catch (Exception ex)
        {
            LoginHint.Text = "Die lokale Anmeldung ist gerade nicht verfügbar.";
            LoginError.Text = ex is MigrationException ? ex.Message :
                "Prüfe die lokale MySQL-Einrichtung und ob Port 33307 belegt ist. Klicke dann erneut auf „Anmelden“.";
            LoginError.Visibility = Visibility.Visible;
            AutomationProperties.SetHelpText(SignIn, LoginError.Text);
            return null;
        }
        finally { SignIn.IsEnabled = true; }
        LoginHint.Text = enabled
            ? "Verwende deine lokalen Zugangsdaten für diese App."
            : "Lass beide Felder leer. Dein erstes Admin-Konto legst du unter „Einstellungen“ an.";
        AutomationProperties.SetHelpText(SignIn, LoginHint.Text);
        return enabled;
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

    private async void OpenDashboard(object sender, RoutedEventArgs e)
    {
        if (!SignIn.IsEnabled) return;
        string? signedInEmail = null;
        string email = Email.Text.Trim(), password = Password.Password;
        Password.Clear();
        Email.IsEnabled = Password.IsEnabled = false;
        try
        {
            if (await RefreshLogin() is not bool enabled) return;
            SignIn.IsEnabled = false;
            if (enabled && !await Task.Run(() => login.Verify(email, password)))
            {
                LoginError.Text = "E-Mail-Adresse oder Passwort ist falsch.";
                LoginError.Visibility = Visibility.Visible;
                Password.IsEnabled = true;
                Password.Focus();
                return;
            }
            if (enabled) signedInEmail = email;
        }
        catch (Exception)
        {
            LoginError.Text = "Die lokale MySQL-Datenbank ist nicht erreichbar. Bitte versuche es erneut.";
            LoginError.Visibility = Visibility.Visible;
            return;
        }
        finally { SignIn.IsEnabled = Email.IsEnabled = Password.IsEnabled = true; }

        Email.Clear();
        var dashboard = new Dashboard(signedInEmail);
        if (directory != Draft.DefaultFolder && !dashboard.Editor.LoadDraft(directory)) return;
        dashboard.SignOut.Click += ReturnToLogin;
        ShowView(dashboard, dashboard.Overview);
    }

    private void ReturnToLogin(object sender, RoutedEventArgs e)
    {
        if (Content is not Dashboard dashboard || !dashboard.Editor.ConfirmLeave()) return;
        _ = RefreshLogin();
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
