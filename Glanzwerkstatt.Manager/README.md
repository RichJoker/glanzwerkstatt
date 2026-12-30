# Glanzwerkstatt Manager

Klicke auf **Anmelden** oder drücke **Enter**, um das Dashboard zu öffnen.
Beide Felder dürfen leer bleiben. **Abmelden** unten links führt zurück zum
Anmeldebildschirm. Beim Wechsel ins Dashboard werden die Eingaben gelöscht.
Die Vorschau prüft, speichert und überträgt keine Zugangsdaten.

![Anmeldebildschirm der Windows-App](docs/Anmeldung.png)

## Dashboard

![Dashboard mit Website-Übersicht, letzten Änderungen und Speicherplatz](docs/Dashboard.png)

Die Zahlen und Änderungen zeigen einen festen Stand vom 30. Dezember 2026.
Die Inhalte stammen aus dem lokalen Website-Projekt, die Speicherangaben
aus der Plesk-Übersicht des gesamten Hostingpakets. Die App ruft keine
Live-Daten ab. Die weiteren Menüpunkte zeigen die geplanten Bereiche und
haben noch keine Funktion.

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
