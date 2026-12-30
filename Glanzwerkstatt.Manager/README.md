# Glanzwerkstatt Manager

Die erste Windows-Vorschau zeigt den Anmeldebildschirm. Die Felder nehmen
Testeingaben an und verdecken das Passwort. **Anmelden** ist deaktiviert.
Es gibt keine Prüfung, Speicherung oder Übertragung der Eingaben.
Bitte nur erfundene Daten verwenden.

![Anmeldebildschirm der Windows-App](docs/Anmeldung.png)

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

Die App verwendet WPF. Fahrzeugbild, Logo, Symbol und Cormorant Garamond
stammen aus den vorhandenen Website-Assets und sind in der App eingebettet.
Die [Schriftlizenz](Assets/CormorantGaramond-LICENSE.txt) liegt bei.
Der Manager läuft unabhängig von der Website und gehört nicht in das
öffentliche Webverzeichnis.
