# ASF-Notifier

Benachrichtigungen für ArchiSteamFarm 7 über Discord-Webhooks, Telegram und ntfy. Ein Ziel genügt. Alle eingerichteten Ziele erhalten dieselben ausgewählten Ereignisse.

[Release herunterladen](https://github.com/Exadious/ASF-Notifier/releases/latest/download/ASF-Notifier.zip) · [Changelog](CHANGELOG.md)

## Installation im Docker-Container

1. ASF stoppen und das ZIP in einen eigenen Ordner `plugins/ASF-Notifier/` entpacken. Die Datei `ASF-Notifier.dll` muss dort genau einmal vorhanden sein.
2. Die mitgelieferte `ASF-Notifier.example.json.config` als `config/ASF-Notifier.json.config` in das dauerhaft eingebundene ASF-Konfigurationsverzeichnis kopieren. Die Endung `.config` beibehalten. Alternativ die unten angegebenen Container-Variablen verwenden.
3. Gewünschte Ziele eintragen. Ohne Ziel bleibt der Versand aus. Die Konfiguration enthält Zugangsdaten. Zugriff auf das ASF-Konto beschränken und die Datei aus öffentlichen Sicherungen und Git heraushalten.
4. ASF starten. In der Befehlsansicht `notifier status` prüfen. Mit `notifier test` eine echte Testnachricht an alle aktiven Ziele senden.

## Discord

In einem privaten Discord-Kanal unter **Kanal bearbeiten → Integrationen → Webhooks** einen Webhook erstellen. Die URL nur lokal in `DiscordWebhook` eintragen. Die URL ist ein Zugangsschlüssel. Bei Veröffentlichung den Webhook ersetzen. Unterstützt werden HTTPS-URLs auf discord.com ohne zusätzliche Abfrageparameter. Discord-Erwähnungen sind deaktiviert.

```json
{
  "Enabled": true,
  "DiscordWebhook": "https://discord.com/api/webhooks/ID/TOKEN",
  "Events": ["Connection", "Farming", "Cards", "Offers", "Licenses", "Errors", "Updates"]
}
```

Die Platzhalter durch die vollständige kopierte URL ersetzen. Ein Webhook reicht aus. Ein Discord-Bot ist dafür nicht erforderlich.

## Weitere Ziele

| Feld | Container-Variable | Wert |
| --- | --- | --- |
| DiscordWebhook | ASF_NOTIFIER_DISCORD_WEBHOOK | Discord-Webhook |
| TelegramToken | ASF_NOTIFIER_TELEGRAM_TOKEN | Bot-Token von @BotFather |
| TelegramChatId | ASF_NOTIFIER_TELEGRAM_CHAT_ID | Chat-ID als Zeichenkette oder @Kanalname |
| NtfyUrl | ASF_NOTIFIER_NTFY_URL | HTTPS-URL mit einem Topic, z. B. https://push.example.org/asf |
| NtfyToken | ASF_NOTIFIER_NTFY_TOKEN | Optionales Bearer-Token |

Telegram-Bot zuerst im gewünschten Chat starten bzw. ihm die nötigen Senderechte geben. Bei ntfy ein zugriffsgeschütztes Topic verwenden und in der App abonnieren. Ein öffentliches Topic kann von Dritten mitgelesen werden. Container-Variablen überschreiben die jeweiligen Dateifelder. Änderungen an Container-Variablen erfordern eine Neuerstellung des Containers mit den neuen Werten.

## Befehle

| Befehl | Berechtigung | Funktion |
| --- | --- | --- |
| `notifier status` | Master | Version, Zielnamen, Warteschlange und letztes Ergebnis |
| `notifier test` | Owner | Sendet einen Test an alle konfigurierten Ziele |
| `notifier reload` | Owner | Liest die Datei neu ein. Bei Fehler bleibt die letzte gültige Einstellung aktiv |
| `notifier updates` | Master | Fragt aktuelle Releases auf GitHub ab und meldet neuere Versionen bei aktiviertem Updates-Ereignis |

## Ereignisse

Die Liste `Events` wählt Meldungen global für alle Bots aus. Ohne Liste sind alle Ereignisse aktiv. `[]` unterdrückt reguläre Meldungen. `"Enabled": false` deaktiviert auch den Testversand.

| Ereignis | Auslöser |
| --- | --- |
| Connection | Steam-Anmeldung, erneute Anmeldung und Trennung eines angemeldeten Bots |
| Farming | ASF meldet den Abschluss eines tatsächlichen Farming-Durchlaufs |
| Cards | Bestandszuwachs bei normalen und glänzenden Sammelkarten |
| Offers | Anzahl neuer Kandidaten im Sammellauf von ASFFreeGames |
| Licenses | Bestätigter Neubesitz mit App- oder Paket-ID und Steam-Link |
| Errors | Erkannte Lizenzfehler und leere Zuteilungen. Ein späterer Wiederholungsversuch kann trotzdem erfolgreich sein |
| Updates | Neuere stabile Releases der geladenen Plugins ASF-Notifier, ASFFreeGames und ASF-Scheduler unter Exadious |

**Voraussetzungen und Grenzen**

- Connection, Farming und Cards nutzen ASF-Ereignisse. Ein beendeter Container kann seinen eigenen Ausfall nicht melden. Der erste erfolgreiche Inventarabruf nach Anmeldung bildet den Ausgangswert. Neue Gegenstände und das Farming-Ende lösen Folgeprüfungen aus. Vor der Prüfung entfernte Karten können fehlen. Ein Zugang kann auch aus einem Tausch stammen.
- Offers, Licenses und Errors nutzen bekannte Info-Meldungen von [ASFFreeGames 2.9.0.0](https://github.com/Exadious/ASFFreeGames/releases/tag/v2.9.0.0). Das Plugin startet keine Sammelläufe. Die Vorschau allein löst keine Angebotsmeldung aus. Bei geändertem Protokollformat oder unterdrückten Meldungen können Benachrichtigungen fehlen. Ein einfaches OK ist keine bestätigte Lizenz.
- Die Updateprüfung läuft erstmals nach etwa zwei Minuten und anschließend etwa alle zwölf Stunden. Sie meldet Versionen. Die Installation steuert ASF über seine eigenen Plugin-Update-Einstellungen.
- Die Ziele erhalten Bot- oder Loggernamen und die ausgewählten Ereignisdaten. Es werden keine vollständigen Protokolle übertragen. Status und Fehler enthalten keine Ziel-URLs. Bei HTTP 429 und 5xx gibt es höchstens einen Wiederholungsversuch bei Wartezeiten bis zehn Sekunden. Die Warteschlange liegt im Arbeitsspeicher und ist auf etwa 256 Meldungen begrenzt. Neustart oder Neuladen kann ausstehende Nachrichten verwerfen. Identische Angebots-, Lizenz- und Fehlermeldungen werden fünf Minuten lang unterdrückt, identische Updates einen Tag.

## Build und Tests

Getestet mit ASF 7.0.0.12 und .NET 11. Die ASF-Programmdateien derselben Version nach `artifacts/asf` entpacken oder `AsfDir` als Umgebungsvariable auf den Ordner mit ArchiSteamFarm.dll, SteamKit2.dll, NLog.dll und System.Composition.AttributedModel.dll setzen.

```sh
dotnet build src -c Release
dotnet run --project tests -c Release
```

Die Tests verwenden simulierte HTTP-Empfänger. Aus dem Build nur `src/bin/Release/net11.0/ASF-Notifier.dll` als Plugin installieren. Die ASF-Abhängigkeiten stellt der Host bereit.

[Discord Webhooks](https://docs.discord.com/developers/resources/webhook) · [Telegram Bot API](https://core.telegram.org/bots/api#sendmessage) · [ntfy](https://docs.ntfy.sh/publish/)
