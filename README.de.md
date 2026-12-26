<div align="center">
  <img src="docs/brand/exadious.png" width="136" alt="Exadious">
  <h1>ASF-Notifier</h1>
  <hr width="85%">
  <p>Erhalte ausgewählte Ereignisse deiner ASF-Bots über Discord, Telegram oder ntfy.</p>
  <p>
    <img alt="Release 1.1.0.0" src="https://img.shields.io/badge/Release-1.1.0.0-E8212B?style=for-the-badge&amp;labelColor=1B191A">
    <img alt="ASF 7" src="https://img.shields.io/badge/ASF-7-242122?style=for-the-badge&amp;labelColor=B81721">
    <img alt=".NET 11" src="https://img.shields.io/badge/.NET-11-E8212B?style=for-the-badge&amp;labelColor=1B191A">
  </p>
  <p><a href="https://github.com/Exadious/ASF-Notifier/releases/download/1.1.0.0/ASF-Notifier.zip">Herunterladen</a> · <a href="https://github.com/Exadious/ASF-Notifier/releases/tag/1.1.0.0">Versionshinweise</a> · <a href="CHANGELOG.md">Änderungen</a></p>
  <p><a href="README.md">English</a> · <strong>Deutsch</strong> · <a href="README.fr.md">Français</a> · <a href="README.ru.md">Русский</a></p>
</div>

## Über das Projekt

Wer mehrere ArchiSteamFarm-Bots betreibt, kann ihren Verbindungsstatus in einer gemeinsamen Discord-Nachricht prüfen. Wenn ein Bot die Verbindung verliert, erhältst du auf Wunsch zusätzlich eine Meldung an alle eingerichteten Ziele.

## Funktionen

<p align="left">
  <img width="367" src="docs/features/de/screen.svg" alt="ASF Monitor — Sieh Bot- und Pluginstatus in einer Discord-Nachricht.">&nbsp;&nbsp; <img width="367" src="docs/features/de/message.svg" alt="Benachrichtigungen — Wähle die Ereignisse für alle Ziele aus."></p>

<p align="left">
  <img width="367" src="docs/features/de/check.svg" alt="Steam-Lizenzen — Erkenne bestätigte Zugänge aus ASFFreeGames.">&nbsp;&nbsp; <img width="367" src="docs/features/de/search.svg" alt="Versionsprüfung — Prüfe drei Exadious-Plugins auf neue Versionen."></p>

## Feste Discord-Statusnachricht ab 1.1.0.0

Der vorhandene Discord-Webhook reicht aus. Nach dem Start erstellt **ASF Monitor** eine Nachricht mit türkisfarbenem Rand, Bot-Status, geladenen Plugins, Versionen, Legende und Zeitstempel. Sie wird ungefähr jede Minute sowie kurz nach An- und Abmeldung bearbeitet. Alle Bots einer ASF-Instanz teilen sich eine Nachricht. Weitere Ereignisse bleiben separat. Die Nachricht wird nicht automatisch angepinnt. Der Avatar kommt aus der Discord-Webhook-Konfiguration.

- 🟢 Die installierte Version ist mindestens so neu wie das letzte stabile Release.
- 🟡 Ein neueres stabiles Release ist verfügbar.
- 🔴 Die Versionsprüfung oder das Lesen des Plugins ist fehlgeschlagen.
- ⚪ Noch keine Prüfung oder kein bekanntes Repository. Die Farben sind kein Funktionstest des Plugins.

Die Updateprüfung für die drei Exadious-Plugins läuft auch bei ausgeschalteten separaten Update-Meldungen, solange der Monitor aktiv ist. Mit `"DiscordMonitor": false` lässt sich nur die feste Anzeige abschalten. Bereits veröffentlichte Nachrichten bleiben erhalten. Bei gestopptem Container bleibt der letzte Stand sichtbar. Der Zeitstempel zeigt die letzte Aktualisierung an.

**Speicherort auf dem NAS** — Die Konfiguration gehört neben `ASF.json` in den eingebundenen ASF-Konfigurationsordner, nicht in den Plugin-Ordner. Dort speichert der Monitor pro Webhook die Nachrichten-ID in `ASF-Notifier.<Webhook-ID>.message-id`. Diesen Ordner dauerhaft und beschreibbar einbinden. Pro Webhook nur eine Instanz mit derselben Statusdatei betreiben.

Bei gelöschter Nachricht wird nach Discord-Fehler 10008 automatisch Ersatz erstellt. Steht nach einem unklaren Versandfehler `pending` in der ID-Datei, Discord zuerst prüfen. Bei vorhandener Nachricht die numerische Nachrichten-ID in die Datei eintragen. Nur wenn keine Nachricht angelegt wurde, die Datei entfernen. Danach `notifier refresh` ausführen. Die Datei enthält kein Webhook-Token.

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
| `notifier preview` | Master | Zeigt Bot- und Pluginstatus lokal an |
| `notifier refresh` | Owner | Erstellt oder aktualisiert die feste Discord-Nachricht |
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

## Mitwirkende

Exadious

<div align="center">

EXADIOUS

BUILDING TOOLS. CREATING EXPERIENCES.

Made with passion by Exadious.

</div>
