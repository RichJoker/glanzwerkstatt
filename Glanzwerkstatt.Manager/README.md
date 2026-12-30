# Glanzwerkstatt Manager

Klicke auf **Anmelden** oder drücke **Enter**, um das Dashboard zu öffnen.
Beide Felder dürfen leer bleiben. **Abmelden** unten links führt zurück zum
Anmeldebildschirm. Beim Wechsel ins Dashboard werden die Eingaben gelöscht.
Die Vorschau prüft, speichert und überträgt keine Zugangsdaten.

![Anmeldebildschirm der Windows-App](docs/Anmeldung.png)

## Dashboard

![Dashboard mit Website-Übersicht, letzten Änderungen und Speicherplatz](docs/Dashboard.png)

Die Anzahl der sichtbaren Pakete, Fotos und Videos folgt dem lokalen Entwurf.
Änderungsverlauf und Speicherplatz zeigen den Stand vom 30. Dezember 2026.
Die Speicherangaben beziehen sich auf das gesamte Hostingpaket. Ablage und
Scannen sind noch in Planung.

## Website-Inhalte bearbeiten

![Texteditor mit Vorschau, Suche und Eingabefeldern](docs/Editor.png)

Wähle links einen Bereich. Über die Suche findest du bestehende Einträge.
In schmalen Fenstern öffnet das Listensymbol die Auswahl. Das Plus fügt
einen Eintrag hinzu. Über die Pfeile verschiebst du ihn bei leerer Suche.
Das Symbol mit dem diagonalen Pfeil öffnet eine größere Vorschau.

- **Seiten & Inhalte** enthält 31 Textblöcke aus Startseite und Galerie
  mit Überschriften, Beschreibungen, Kontaktangaben, Buttontexten und Links.
- **Pakete & Preise** enthält drei Pakete und 37 Preiszeilen. Die Gruppe
  „Pakete“ bestimmt die Anzahl im Dashboard. Paketpreise und einzelne
  Preiszeilen lassen sich unabhängig voneinander ändern.
- **Galerie** zeigt die 12 Fotos und 13 Videovorschaubilder der Website.
  Du kannst Titel, Kategorien, Alternativtexte, Sichtbarkeit und Reihenfolge
  ändern. Neue Fotos lassen sich einzeln oder zusammen hinzufügen.
  JPEG, PNG und WebP werden bis 32 MB pro Bild unterstützt. Die App
  bearbeitet keine Videodateien.
- **Banner** und **Pop-ups** enthalten beim ersten Start jeweils ein deaktiviertes Beispiel.
  Du kannst Text, Link, Farben, Zielseiten und Zeitraum festlegen.
  Pop-ups unterstützen zusätzlich ein Bild und die Anzeigehäufigkeit.
  Diese Einstellungen werden mit dem Entwurf gespeichert.

**Speichern** oder **Strg+S** sichert alle Bereiche gemeinsam. Die App
lädt beim nächsten Start den Entwurf aus
`%LOCALAPPDATA%\Glanzwerkstatt.Manager\Entwurf.zip`. Diese Datei enthält
die Texte und Kopien der importierten Bilder. Die Originale bleiben
unverändert. Der gebogene Pfeil neben „Speichern“ verwirft nach
Bestätigung alle Änderungen seit der letzten Speicherung.

Die Vorschau zeigt einzelne Inhalte. Die Ausgangsdaten sind in der App
enthalten. Es gibt keine automatische Synchronisierung, Veröffentlichung
oder Verbindung zu Plesk. Die HTML-Dateien der Website bleiben unverändert.

## Website-Stand wiederherstellen

Unter **Einstellungen → Factory Reset** setzt du nach Bestätigung alle fünf
Bereiche auf den mitgelieferten Stand der lokalen Website vom 30.12.2026
zurück. Die App stellt Texte, Pakete, Preise, Galerie und Reihenfolge wieder
her. Banner und Pop-ups sind anschließend leer, auch die Beispiele entfallen.
Die App speichert das Ergebnis sofort. Ein späterer Stand der Live-Website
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

Die App verwendet WPF. Fahrzeugbilder, Logo, Symbol und Cormorant Garamond
stammen aus den vorhandenen Website-Assets und sind in der App eingebettet.
Die [Schriftlizenz](Assets/CormorantGaramond-LICENSE.txt) liegt bei.
Der Manager läuft unabhängig von der Website und gehört nicht in das
öffentliche Webverzeichnis.

## Editor testen

Im Projektordner startet der folgende Befehl die Prüfungen mit einem
temporären Entwurf. Er benötigt keine weiteren Pakete.

```powershell
dotnet run --project Tests/ManagerChecks.csproj
```
