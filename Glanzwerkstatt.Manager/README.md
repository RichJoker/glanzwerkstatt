# Glanzwerkstatt Manager

Klicke auf **Anmelden** oder drücke **Enter**, um das Dashboard zu öffnen.
Beide Felder dürfen leer bleiben. **Abmelden** unten links führt zurück zum
Anmeldebildschirm. Beim Wechsel ins Dashboard werden die Eingaben gelöscht.
Unter **Einstellungen → Anmeldung** kannst du für dieses Windows-Profil
eine E-Mail-Adresse und ein Passwort mit mindestens 12 Zeichen einrichten.
Ab der nächsten Anmeldung prüft der Manager beides lokal. Zum Deaktivieren
gibst du in den Einstellungen dein aktuelles Passwort ein.

Die Datei `Anmeldung.json` enthält die E-Mail-Adresse, einen zufälligen
Salt und einen Passwortprüfwert. Die Anmeldung gilt nur für die App.
Dateien im Windows-Profil bleiben über den Explorer zugänglich.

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

**Ablage → Importieren** kopiert PDFs, JPEGs und PNGs nach
`%LOCALAPPDATA%\Glanzwerkstatt.Manager\Dokumente`. Dort kannst du Dateien
suchen, öffnen, umbenennen und nach Bestätigung löschen. Gleichnamige Kopien
bekommen einen Nummernzusatz. **Ordner öffnen** zeigt die Dateien im Explorer.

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

## Unter Windows starten

Zum Bauen und Starten wird das .NET-10-SDK für Windows benötigt.
Öffne PowerShell im Ordner `Glanzwerkstatt.Manager` und führe den Befehl aus.

```powershell
dotnet run -c Release
```

Nach dem ersten Build lässt sich
`bin\Release\net10.0-windows\Glanzwerkstatt.Manager.exe` direkt öffnen.
Die Begleitdateien müssen im selben Ordner bleiben. Zum Ausführen genügt die
.NET 10 Desktop Runtime für Windows.

Für einen anderen PC erzeugt `dotnet publish -c Release` ein Paket unter
`bin\Release\net10.0-windows\publish`. Kopiere den vollständigen Ordner
einschließlich `Website`. Persönliche Entwürfe und Dokumente sind darin
nicht enthalten.

Die App verwendet WPF. Fahrzeugbilder, Logo, Symbol und Cormorant Garamond
stammen aus den vorhandenen Website-Assets und sind in der App eingebettet.
Die [Schriftlizenz](Assets/CormorantGaramond-LICENSE.txt) liegt bei.
Der Manager läuft unabhängig von der Website und gehört nicht in das
öffentliche Webverzeichnis.

## Lokale Funktionen testen

Im Projektordner startet der folgende Befehl die Prüfungen mit einem
temporären Entwurf. Er benötigt keine weiteren Pakete.

```powershell
dotnet run --project Tests/ManagerChecks.csproj
```
