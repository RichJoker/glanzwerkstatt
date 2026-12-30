using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Glanzwerkstatt.Manager;

public partial class ResetSettings : UserControl
{
    private Draft draft = null!;
    private LocalLogin login = null!;
    private bool loginEnabled;
    internal event EventHandler? DraftReplaced;

    public ResetSettings()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) return;
            LoginPassword.Clear();
            LoginRepeat.Clear();
        };
    }

    internal void Open(Draft data)
    {
        draft = data;
        login = new LocalLogin(data.Folder);
        Feedback.Visibility = Visibility.Collapsed;
        LoginFeedback.Visibility = Visibility.Collapsed;
        RefreshLogin();
        RefreshBackups();
        Scroll.ScrollToTop();
    }

    private void RefreshLogin()
    {
        LoginEmail.Clear();
        LoginPassword.Clear();
        LoginRepeat.Clear();
        try { loginEnabled = login.Enabled; }
        catch (Exception)
        {
            LoginStatus.Text = "Die lokale Anmeldung konnte nicht gelesen werden.";
            LoginForm.Visibility = Visibility.Collapsed;
            return;
        }

        LoginForm.Visibility = Visibility.Visible;
        LoginStatus.Text = loginEnabled ? "Anmeldung mit Passwort aktiv" : "Direktzugang ohne Passwort aktiv";
        EmailField.Visibility = RepeatField.Visibility = loginEnabled ? Visibility.Collapsed : Visibility.Visible;
        SecretLabel.Content = loginEnabled ? "_Aktuelles Passwort" : "_Passwort (mindestens 12 Zeichen)";
        ChangeLogin.Content = loginEnabled ? "Anmeldung deaktivieren" : "Anmeldung aktivieren";
    }

    private void UpdateLogin(object sender, RoutedEventArgs e)
    {
        string message;
        try
        {
            if (loginEnabled)
            {
                login.Disable(LoginPassword.Password);
                message = "Das Dashboard ist wieder ohne Zugangsdaten erreichbar.";
            }
            else
            {
                if (LoginPassword.Password != LoginRepeat.Password)
                    throw new ArgumentException("Die Passwörter stimmen nicht überein.");
                login.Enable(LoginEmail.Text, LoginPassword.Password);
                message = "Nach dem Abmelden brauchst du deine E-Mail-Adresse und dein Passwort.";
            }
            RefreshLogin();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            message = ex.Message;
        }
        catch (UnauthorizedAccessException)
        {
            message = "Prüfe dein Passwort und die Zugriffsrechte für dein Windows-Benutzerprofil.";
        }
        catch (Exception)
        {
            message = "Die Anmeldung konnte nicht geändert werden. Öffne die Einstellungen erneut.";
        }
        finally
        {
            LoginPassword.Clear();
            LoginRepeat.Clear();
        }
        LoginFeedback.Text = message;
        LoginFeedback.Visibility = Visibility.Visible;
        LoginFeedback.BringIntoView();
    }

    private void RefreshBackups()
    {
        FileInfo[] files;
        try { files = draft.Backups(); }
        catch (IOException) { files = []; Report("Die Sicherungen konnten nicht gelesen werden."); }
        catch (UnauthorizedAccessException) { files = []; Report("Zugriff auf die Sicherungen verweigert."); }
        Backups.ItemsSource = files;
        Backups.SelectedIndex = files.Length > 0 ? 0 : -1;
        RestoreControls.Visibility = files.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        NoBackup.Visibility = files.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void RequestReset(object sender, RoutedEventArgs e)
    {
        ChangeDraft(null);
    }

    private void RequestRestore(object sender, RoutedEventArgs e)
    {
        if (Backups.SelectedItem is FileInfo backup) ChangeDraft(backup);
    }

    private void ChangeDraft(FileInfo? backup)
    {
        string action = backup == null ? "Factory Reset" : "Sicherung wiederherstellen";
        string question = backup == null
            ? "Alle fünf Bereiche auf den Website-Stand vom 30.12.2026 zurücksetzen? Eigene Banner und Pop-ups werden dabei entfernt."
            : $"Den Entwurf durch die Sicherung vom {backup.LastWriteTime:dd.MM.yyyy} um {backup.LastWriteTime:HH:mm:ss} Uhr ersetzen?";
        if (MessageBox.Show(Window.GetWindow(this), question + "\n\nDein aktueller Entwurf wird vorher lokal gesichert. Die Live-Website bleibt unverändert.",
            action, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;

        try
        {
            if (backup == null) draft.FactoryReset();
            else draft.Restore(backup);
        }
        catch (Exception ex)
        {
            MessageBox.Show(Window.GetWindow(this), "Der Entwurf konnte nicht ersetzt werden.\n\n" + ex.Message,
                            action, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DraftReplaced?.Invoke(this, EventArgs.Empty);
        Report(backup == null ? "Website-Stand wiederhergestellt und lokal gespeichert."
                              : "Sicherung wiederhergestellt und lokal gespeichert.");
        RefreshBackups();
    }

    private void Report(string message)
    {
        Feedback.Text = message;
        Feedback.Visibility = Visibility.Visible;
    }

    private void ResizePage(object sender, SizeChangedEventArgs e)
    {
        bool compact = ActualWidth < 590;
        Page.Margin = compact ? new Thickness(16, 16, 20, 26) : new Thickness(40, 26, 40, 36);
        Title.FontSize = compact ? 34 : 45;
        LoginForm.Width = Math.Clamp(ActualWidth - Page.Margin.Left - Page.Margin.Right, 0, 440);
        Shade.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
        Banner.MinHeight = compact ? 122 : 156;
        Caption.Margin = compact ? new Thickness(14) : new Thickness(28, 22, 28, 22);
    }
}
