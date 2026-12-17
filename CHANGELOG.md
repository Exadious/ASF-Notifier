# ASF-Notifier 1.1.0.0 (2026-12-17)

## Permanenter Discord-Monitor

- Eine gemeinsame Discord-Nachricht mit Bot-Status, geladenen Plugin-Versionen, farbigen Update-Hinweisen und Zeitstempel. Separate Ereignisse bleiben erhalten.
- Automatische Aktualisierung jede Minute sowie bei Verbindungswechseln. Speicherung der Nachrichten-ID im ASF-Konfigurationsordner für Neustarts.
- Neue Befehle `notifier preview` und `notifier refresh`. Mit `DiscordMonitor: false` lässt sich die Anzeige abschalten.
- Bestehende Discord-Konfiguration weiterverwenden. Der Monitor ist standardmäßig aktiv, wenn ein Webhook eingerichtet ist.
- 50 Prüfungen bestanden. Lokale ASF-7-Vorschau mit sechs Plugins und echten GitHub-Versionen getestet. Discord-Erstellung und Bearbeitung mit simulierten Antworten geprüft.

[Installation und Hinweise zur Nachrichten-ID](https://github.com/Exadious/ASF-Notifier/blob/1.1.0.0/README.md)

---

# ASF-Notifier 1.0.0.0 (2026-12-17)

Erste öffentliche Version für ASF 7 mit deutschen Benachrichtigungen.

- Discord-Webhooks, Telegram und ntfy parallel oder einzeln verwendbar.
- Bot online und offline, Farming-Abschluss und neue Sammelkarten.
- Neue Angebote, bestätigte Lizenzen und Aktivierungsfehler über ASFFreeGames 2.9.0.0.
- GitHub-Updateprüfung für ASF-Notifier, ASFFreeGames und ASF-Scheduler.
- Ereignisfilter, begrenzte Warteschlange, Wiederholungsversuche und Schutz vor doppelten Meldungen.
- Befehle `notifier status`, `notifier test`, `notifier reload` und `notifier updates`.

[Installation und Konfiguration](https://github.com/Exadious/ASF-Notifier/blob/1.0.0.0/README.md)

35 lokale Prüfungen mit simulierten Empfängern. Keine realen Webhooks oder Steam-Konten für die Zustellung getestet.
