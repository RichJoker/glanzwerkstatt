# Glanzwerkstatt Manager

Beim ersten Start ohne Konto lässt du beide Felder leer und klickst auf
**Anmelden**. Bis zum Einrichten des ersten Kontos ist der Direktzugang aktiv.

1. Öffne **Einstellungen → Anmeldung und Admins**.
2. Gib deine E-Mail-Adresse und zweimal ein Passwort mit mindestens 12 Zeichen
   ein. Klicke auf **Anmeldung aktivieren**.
3. Klicke unten links auf **Abmelden** und melde dich mit deinem Konto an.
4. Unter **Einstellungen → Admin hinzufügen** kannst du weitere Konten anlegen.
   Bestätige das Hinzufügen und Entfernen anderer Admins mit deinem Passwort.

Alle Admins haben Zugriff auf dieselbe Ablage und denselben Website-Entwurf.
Wenn nur noch ein Konto besteht, kann sein Inhaber die Anmeldung mit seinem
Passwort deaktivieren. Dabei wird dieses Konto entfernt und der Direktzugang
wieder aktiviert. Bei einem Datenbankfehler bleibt die Anmeldung gesperrt.

![Anmeldebildschirm der Windows-App](docs/Anmeldung.png)

## Dashboard

![Dashboard mit Website-Übersicht, letzten Änderungen und Speicherplatz](docs/Dashboard.png)

Mit **Seite bearbeiten** öffnest du den Einstieg der Startseite. Ein Klick
auf ein Foto führt direkt zum passenden Galerieeintrag. Auch die Zahlen für
Seiten, Pakete, Bilder und Videos öffnen den jeweiligen Editor. Die Anzahl
der sichtbaren Pakete, Fotos und Videos folgt dem lokalen Entwurf.
Darunter siehst du die letzten drei Speichervorgänge einschließlich
Zurücksetzen und Wiederherstellen. Der Speicherplatz bezieht sich auf
das lokale Laufwerk, auf dem dein Entwurf liegt.

## Die Website auf diesem PC öffnen

1. Öffne einen Bereich, z. B. **Seiten & Inhalte**, und bearbeite einen Eintrag.
2. Klicke links unten auf **Website öffnen**. In schmalen Fenstern findest du
   die Funktion oben rechts über den Globus. Der Standardbrowser zeigt die
   Startseite oder bei Galerieinhalten die Galerie. Offene Änderungen siehst
   du als separate Vorschau im Ordner `Vorschau`.
3. Mit **Speichern** oder **Strg+S** übernimmst du alle Bereiche in den
   lokalen Entwurf und die lokale Website. Aktualisiere bereits offene
   Browserfenster mit **Strg+R**.

Die gespeicherte Website kannst du auch bei geschlossener App mit einem
Doppelklick auf `%LOCALAPPDATA%\Glanzwerkstatt.Manager\Website\index.html`
öffnen. Die App verwendet die Vorlagen, Bilder, Schriften und Videos aus
dem Website-Projekt oder dem vollständigen Ausgabeordner. Die großen
Videodateien bleiben an ihrem ursprünglichen Speicherort. Nach einem
Umzug des Projekts öffnest du die Website einmal aus dem Manager.
Die Karte und externe Links brauchen beim Aufruf Internetzugang.

## Website-Inhalte bearbeiten

![Texteditor mit Vorschau, Suche und Eingabefeldern](docs/Editor.png)

Wähle links einen Bereich. In schmalen Fenstern öffnest du die Navigation
über das Menü oben links. Mit **Esc** kannst du es wieder schließen.
Über die Suche findest du bestehende Einträge. In schmalen Fenstern
führt der Pfeil nach links zurück zur Auswahl. Das Plus fügt
einen Eintrag hinzu. Über die Pfeile verschiebst du ihn bei leerer Suche.
Das Symbol mit dem diagonalen Pfeil öffnet eine größere Vorschau.

- **Seiten & Inhalte** enthält 31 Textblöcke aus Startseite und Galerie
  mit Überschriften, Beschreibungen, Kontaktangaben, Buttontexten und Links.
  Bestehende Blöcke haben einen festen Platz auf der Seite. Neue Blöcke
  ordnest du über den Bereich „Galerie“, „Leistungen“, „Ablauf“, „Kontakt“
  oder „Rechtliches“ zu. Weitere Blöcke erscheinen unter dem Einstieg der Startseite.
- **Pakete & Preise** enthält drei Pakete und 37 Preiszeilen. Die Gruppe
  „Pakete“ bestimmt die Anzahl im Dashboard. Paketpreise und einzelne
  Preiszeilen lassen sich unabhängig voneinander ändern. Mit „Bereich · Untergruppe“
  im Feld „Bereich“ bestimmst du den Reiter und die Gruppierung der Preise.
- **Galerie** zeigt die 12 Fotos und 13 Videovorschaubilder der Website.
  Du kannst Titel, Kategorien, Alternativtexte, Sichtbarkeit und Reihenfolge
  ändern. Neue Fotos lassen sich einzeln oder zusammen hinzufügen.
  JPEG, PNG und WebP werden bis 32 MB pro Bild unterstützt. Die App
  bearbeitet keine Videodateien.
- **Banner** und **Pop-ups** enthalten beim ersten Start jeweils ein deaktiviertes Beispiel.
  Du kannst Text, Link, Farben, Zielseiten und Zeitraum festlegen.
  Pop-ups unterstützen zusätzlich ein Bild und die Anzeigehäufigkeit.
  Schalte **Aktiv** ein und wähle „Alle Seiten“, „Startseite“ oder „Galerie“.
  Start- und Enddatum zählen jeweils mit. Zum wiederholten Testen eines
  Pop-ups im Browser wähle „Bei jedem Seitenaufruf“.

![Galerie mit ausgewähltem Foto und den zugehörigen Eingabefeldern](docs/Galerie.png)

**Speichern** oder **Strg+S** sichert alle Bereiche gemeinsam. Die App
lädt beim nächsten Start den Entwurf aus
`%LOCALAPPDATA%\Glanzwerkstatt.Manager\Entwurf.zip`. Diese Datei enthält
die Texte und Kopien der importierten Bilder. Die Originale bleiben
unverändert. Der gebogene Pfeil neben „Speichern“ verwirft nach
Bestätigung alle Änderungen seit der letzten Speicherung.

Das Projekt und die öffentliche Website bleiben unverändert. Die lokale
Website enthält Entwurfsdaten und lokale Dateipfade. Sie ist für diesen
PC vorgesehen. Es gibt keine Synchronisierung oder Verbindung zu Plesk.

## Ablage und Scannen

**Ablage → Importieren** speichert PDFs, JPEGs und PNGs bis zu 127 MiB pro Datei
vollständig in MySQL. Du kannst sie suchen, öffnen, umbenennen und nach Bestätigung
löschen. Gleichnamige Kopien bekommen einen Nummernzusatz. Das Original bleibt erhalten.

Zum Öffnen erzeugt die App eine temporäre Kopie. Änderungen daran musst du
erneut importieren. Beim Abmelden und beim Beenden versucht die App, temporäre
Kopien zu entfernen. Geöffnete Dateien können auf dem PC zurückbleiben.
**Ablage exportieren** kopiert alle Dokumente in einen neuen Ordner unter
`%LOCALAPPDATA%\Glanzwerkstatt.Manager\Dokumentexporte` und öffnet ihn im Explorer.
Diese Kopien bleiben auch nach dem Löschen in der App erhalten.

**Scannen → Scan starten** öffnet die Windows-Scannerauswahl. Du brauchst
dafür einen WIA-fähigen Scanner mit passendem Treiber. Jeder Vorgang legt
eine Seite als JPEG ab. Alternativ kannst du gespeicherte Scans importieren.
Die Dokumente bleiben von der Website, den Entwurfssicherungen und dem
Factory Reset getrennt.

## Website-Stand wiederherstellen

Unter **Einstellungen → Entwurf zurücksetzen** setzt du nach Bestätigung alle fünf
Bereiche auf den mitgelieferten Stand der lokalen Website vom 30.12.2026
zurück. Die App stellt Texte, Pakete, Preise, Galerie und Reihenfolge wieder
her. Banner und Pop-ups sind anschließend leer, auch die Beispiele entfallen.
Die App speichert das Ergebnis sofort und aktualisiert die lokale Website.
Ein späterer Stand der Live-Website
wird nicht automatisch abgerufen.

Vor jedem Reset und jeder Wiederherstellung erstellt die App eine eigene
`Sicherung-….zip` neben `Entwurf.zip`. Darin stecken auch offene Änderungen
und importierte Bilder. Wähle unter **Einstellungen → Lokale Sicherungen**
Datum und Uhrzeit aus und klicke auf **Wiederherstellen**, um einen Entwurf
zurückzuholen. Die Sicherungen bleiben auf diesem PC.

![Factory Reset in den Einstellungen](docs/Einstellungen.png)

## Lokale MySQL-Datenbank

Der Manager verwendet [MySQL 8.4](https://dev.mysql.com/downloads/mysql/8.4.html)
und [MySqlConnector](https://www.nuget.org/packages/MySqlConnector/3.1.0).
Der Server lauscht auf `127.0.0.1:33307` und läuft unter dem aktuellen
Windows-Konto. Die App startet ihn bei Bedarf. Er kann nach dem Schließen
der App weiterlaufen. Es wird kein Windows-Dienst eingerichtet.

- Die Datenbank `glanzwerkstatt` enthält in `admins` die E-Mail-Adressen,
  individuelle Zufallswerte und Passwortprüfwerte (PBKDF2-SHA256).
  Die Tabelle `documents` enthält Namen, Zeitstempel und die Dateiinhalte
  als `LONGBLOB`. Das [Schema](Database/schema.sql) trennt diese Daten vom Entwurf.
- Der Server und die Datendateien liegen unter
  `%LOCALAPPDATA%\Glanzwerkstatt.Manager\MySQL`. Die Einrichtung beschränkt die
  Ordnerrechte auf das Windows-Konto und schützt die Datenbankpasswörter mit
  [Windows DPAPI](https://learn.microsoft.com/dotnet/api/system.security.cryptography.protecteddata)
  für dieses Konto. Die Verbindung verwendet TLS und prüft die lokale CA.
  Die App-Anmeldung ersetzt den Schutz des Windows-Kontos nicht.
- Beim ersten Zugriff übernimmt der Manager die bisherige `Anmeldung.json`
  und unterstützte Dateien aus `Dokumente` gemeinsam in einer Transaktion.
  Die Originale bleiben im Profil. Bei einem Fehler wird die Übernahme
  zurückgerollt. Prüfe die genannte Datei und klicke erneut auf **Anmelden**.
  Neue Dokumente fügst du danach über **Importieren** hinzu.
- Entwurfssicherungen und Factory Reset betreffen nur Website-Inhalte.
  Für unabhängige Kopien der Dokumente nutze **Ablage exportieren**.

## Unter Windows starten

Zum Bauen brauchst du das .NET-10-SDK für Windows. Öffne PowerShell **ohne
Administratorrechte** im Ordner `Glanzwerkstatt.Manager`. Führe die Einrichtung
einmal pro Installation mit dem Windows-Konto aus, das die App nutzen soll.
Das Skript lädt das Windows-x64-Archiv von MySQL und prüft die SHA-256-Prüfsumme.

```powershell
.\Database\Install-MySQL.ps1
dotnet run -c Release
```

Nach dem ersten Build lässt sich
`bin\Release\net10.0-windows\Glanzwerkstatt.Manager.exe` direkt öffnen.
Die Begleitdateien müssen im selben Ordner bleiben. Zum Ausführen genügt die
.NET 10 Desktop Runtime für Windows.

Für einen anderen PC erzeugt `dotnet publish -c Release` ein Paket unter
`bin\Release\net10.0-windows\publish`. Kopiere den vollständigen Ordner
einschließlich `Website` und `Database`. Führe auf dem Ziel-PC zuerst
`.\Database\Install-MySQL.ps1` aus. Das Paket enthält weder persönliche
Entwürfe noch Konten oder Dokumente.

Die App verwendet WPF. Fahrzeugbilder, Logo, Symbol und Cormorant Garamond
stammen aus den vorhandenen Website-Assets und sind in der App eingebettet.
Die [Schriftlizenz](Assets/CormorantGaramond-LICENSE.txt) liegt bei.
Der Manager läuft unabhängig von der Website und gehört nicht in das
öffentliche Webverzeichnis.

## Lokale Funktionen testen

Nach der MySQL-Einrichtung startet der folgende Befehl die Prüfungen mit einem
temporären Entwurf und dem separaten MySQL-Konto `gw_test`. Das Testprogramm
leert die Tabellen der Testdatenbank `glanzwerkstatttest` vor und nach dem Test.
Es prüft vorher den Datenbanknamen und das angemeldete Datenbankkonto.

```powershell
dotnet run --project Tests/ManagerChecks.csproj
```
