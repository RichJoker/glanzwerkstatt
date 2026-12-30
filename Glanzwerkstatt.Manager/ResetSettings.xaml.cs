using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Glanzwerkstatt.Manager;

public partial class ResetSettings : UserControl
{
    private enum LoginAction { Enable, Add, Remove, Disable }
    private sealed record AdminProfile(string Email, bool IsCurrent);

    private Draft draft = null!;
    private LocalLogin login = null!;
    private string? signedInEmail;
    private bool requireNewSession;
    private LoginAction action;
    private string? removeEmail;
    internal event EventHandler? DraftReplaced;

    public ResetSettings()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) ClearPasswords();
        };
    }

    private void ClearPasswords()
    {
        LoginPassword.Clear();
        LoginRepeat.Clear();
        ConfirmPassword.Clear();
    }

    internal void Open(Draft data, string? signedInEmail = null)
    {
        draft = data;
        login = new LocalLogin(data.Folder);
        this.signedInEmail = requireNewSession ? null : signedInEmail?.Trim();
        Feedback.Visibility = Visibility.Collapsed;
        RefreshLogin();
        RefreshBackups();
        Scroll.ScrollToTop();
    }

    private void RefreshLogin()
    {
        LoginEmail.Clear();
        ClearPasswords();
        AdminList.ItemsSource = null;
        AdminPanel.Visibility = LoginForm.Visibility = LoginFeedback.Visibility = SignInHint.Visibility = Visibility.Collapsed;
        try
        {
            if (!login.Enabled)
            {
                LoginStatus.Text = "Direktzugang ohne Passwort aktiv";
                ShowForm(LoginAction.Enable);
                return;
            }

            LoginStatus.Text = "Anmeldung mit Passwort aktiv";
            if (!string.IsNullOrEmpty(signedInEmail))
            {
                var admins = login.AdminEmails().Select(email => new AdminProfile(email,
                    string.Equals(email, signedInEmail, StringComparison.OrdinalIgnoreCase))).ToArray();
                if (admins.Any(item => item.IsCurrent))
                {
                    AdminList.ItemsSource = admins;
                    AdminPanel.Visibility = AdminActions.Visibility = Visibility.Visible;
                    DisableLogin.Visibility = admins.Length == 1 ? Visibility.Visible : Visibility.Collapsed;
                    MultipleHint.Visibility = admins.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
                    return;
                }
            }

            SignInHint.Text = "Melde dich ab und dann mit deinem Administratorkonto an, um die Zugänge zu verwalten.";
            SignInHint.Visibility = Visibility.Visible;
        }
        catch (Exception)
        {
            LoginStatus.Text = "Die Anmeldeeinstellungen konnten nicht geladen werden.";
            SignInHint.Text = "Prüfe die lokale Datenbank und öffne die Einstellungen erneut.";
            SignInHint.Visibility = Visibility.Visible;
        }
    }

    private void StartAdd(object sender, RoutedEventArgs e) => ShowForm(LoginAction.Add);
    private void StartDisable(object sender, RoutedEventArgs e) => ShowForm(LoginAction.Disable);
    private void StartRemove(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: AdminProfile { IsCurrent: false } target })
            ShowForm(LoginAction.Remove, target.Email);
    }

    private void CancelChange(object sender, RoutedEventArgs e) => RefreshLogin();

    private void ShowForm(LoginAction next, string? target = null)
    {
        action = next;
        removeEmail = target;
        LoginEmail.Clear();
        ClearPasswords();
        LoginFeedback.Visibility = AdminActions.Visibility = Visibility.Collapsed;
        LoginForm.Visibility = Visibility.Visible;
        bool first = action == LoginAction.Enable;
        bool creating = first || action == LoginAction.Add;
        EmailField.Visibility = RepeatField.Visibility = creating ? Visibility.Visible : Visibility.Collapsed;
        ActionHint.Visibility = CancelLogin.Visibility = first ? Visibility.Collapsed : Visibility.Visible;
        ConfirmationField.Visibility = action == LoginAction.Add ? Visibility.Visible : Visibility.Collapsed;
        SecretLabel.Content = creating ? "_Passwort (min. 12 Zeichen)" : "Dein _aktuelles Passwort";
        ChangeLogin.Style = (Style)FindResource(creating ? "GoldButton" : "ActionButton");
        (ChangeLogin.Content, ActionHint.Text) = action switch
        {
            LoginAction.Add => ("Admin hinzufügen", "Lege die Zugangsdaten für das neue Konto fest und bestätige mit deinem eigenen Passwort."),
            LoginAction.Remove => ("Admin entfernen", $"„{target}“ verliert den Zugang zum Manager. Alle Inhalte bleiben erhalten."),
            LoginAction.Disable => ("Anmeldung deaktivieren", "Dein Konto wird entfernt. Der Manager lässt sich danach ohne Passwort öffnen."),
            _ => ("Anmeldung aktivieren", "")
        };
        ArrangeForms();
        if (!first)
        {
            if (creating) LoginEmail.Focus();
            else LoginPassword.Focus();
            ChangeLogin.BringIntoView();
        }
    }

    private void UpdateLogin(object sender, RoutedEventArgs e)
    {
        string message;
        try
        {
            if (action is LoginAction.Enable or LoginAction.Add && LoginPassword.Password != LoginRepeat.Password)
                throw new ArgumentException("Die Passwörter stimmen nicht überein.");
            if (action != LoginAction.Enable && string.IsNullOrEmpty(signedInEmail))
                throw new UnauthorizedAccessException();

            switch (action)
            {
                case LoginAction.Enable:
                    login.Enable(LoginEmail.Text, LoginPassword.Password);
                    requireNewSession = true;
                    signedInEmail = null;
                    message = "Das erste Administratorkonto ist eingerichtet.";
                    break;
                case LoginAction.Add:
                    login.AddAdmin(signedInEmail!, ConfirmPassword.Password, LoginEmail.Text, LoginPassword.Password);
                    message = "Das neue Administratorkonto ist eingerichtet.";
                    break;
                case LoginAction.Remove:
                    login.RemoveAdmin(signedInEmail!, LoginPassword.Password, removeEmail!);
                    message = "Das Administratorkonto wurde entfernt.";
                    break;
                default:
                    login.Disable(LoginPassword.Password, signedInEmail);
                    requireNewSession = true;
                    signedInEmail = null;
                    message = "Das Dashboard ist wieder ohne Zugangsdaten erreichbar.";
                    break;
            }
            RefreshLogin();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            message = ex.Message;
        }
        catch (UnauthorizedAccessException)
        {
            message = "Prüfe dein aktuelles Passwort oder melde dich erneut an.";
        }
        catch (Exception)
        {
            message = "Die Anmeldung konnte nicht geändert werden. Prüfe die lokale Datenbank.";
        }
        finally { ClearPasswords(); }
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
        string action = backup == null ? "Entwurf zurücksetzen" : "Sicherung wiederherstellen";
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
        Page.Margin = new Thickness(compact ? 18 : 36);
        Title.FontSize = compact ? 24 : 28;
        Site.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        ArrangeForms();
    }

    private void ArrangeForms()
    {
        bool stacked = ActualWidth < 720;
        FormColumn.Width = new GridLength(stacked ? 0 : 1.45, GridUnitType.Star);
        Place(Account, 0);
        Place(History, 3);
        Place(Reset, 6);

        bool beside = RepeatField.Visibility == Visibility.Visible && (stacked ? ActualWidth >= 520 : ActualWidth >= 890);
        RepeatColumn.Width = new GridLength(beside ? 1 : 0, GridUnitType.Star);
        Grid.SetRow(RepeatField, beside ? 0 : 1);
        Grid.SetColumn(RepeatField, beside ? 1 : 0);
        RepeatField.Margin = beside ? new Thickness(14, 0, 0, 0) : new Thickness(0, 14, 0, 0);

        void Place(FrameworkElement element, int row)
        {
            Grid.SetRow(element, stacked ? row + 1 : row);
            Grid.SetColumn(element, stacked ? 0 : 1);
            element.Margin = stacked ? new Thickness(0, 16, 0, 0) : new Thickness(42, 0, 0, 0);
        }
    }
}
