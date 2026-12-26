<div align="center">
  <img src="docs/brand/exadious.png" width="136" alt="Exadious">
  <h1>ASF-Notifier</h1>
  <hr width="85%">
  <p>Send selected ASF bot events to Discord, Telegram or ntfy.</p>
  <p>
    <img alt="Release 1.1.0.0" src="https://img.shields.io/badge/Release-1.1.0.0-E8212B?style=for-the-badge&amp;labelColor=1B191A">
    <img alt="ASF 7" src="https://img.shields.io/badge/ASF-7-242122?style=for-the-badge&amp;labelColor=B81721">
    <img alt=".NET 11" src="https://img.shields.io/badge/.NET-11-E8212B?style=for-the-badge&amp;labelColor=1B191A">
  </p>
  <p><a href="https://github.com/Exadious/ASF-Notifier/releases/download/1.1.0.0/ASF-Notifier.zip">Download</a> · <a href="https://github.com/Exadious/ASF-Notifier/releases/tag/1.1.0.0">Release notes</a> · <a href="CHANGELOG.md">Changelog</a></p>
  <p><strong>English</strong> · <a href="README.de.md">Deutsch</a> · <a href="README.fr.md">Français</a> · <a href="README.ru.md">Русский</a></p>
</div>

## About the project

Operators running several ArchiSteamFarm bots can check their connections in one shared Discord message. When a bot disconnects, a separate alert can reach every configured destination.

## Features

<p align="left">
  <img width="367" src="docs/features/en/screen.svg" alt="ASF Monitor — See bot and plugin status in one Discord message.">&nbsp;&nbsp; <img width="367" src="docs/features/en/message.svg" alt="Notifications — Choose the events shared by all destinations."></p>

<p align="left">
  <img width="367" src="docs/features/en/check.svg" alt="Steam licenses — Track confirmed additions from ASFFreeGames.">&nbsp;&nbsp; <img width="367" src="docs/features/en/search.svg" alt="Version checks — Check three Exadious plugins for updates."></p>

## Quick start

1. Stop ASF 7. Extract the release ZIP into `plugins/ASF-Notifier/` and check that ASF has only one copy of `ASF-Notifier.dll`.
2. Copy [the example](ASF-Notifier.example.json.config) to `config/ASF-Notifier.json.config` beside `ASF.json`. Keep the final extension. In Docker, mount this directory persistently with write access.
3. Set at least one destination. Restrict file access to the ASF account. Keep credentials out of Git and public backups.
4. Start ASF and run `notifier status`. Check the destination names. As Owner, run `notifier test` to send a real message to each active destination.

## Configuration

Environment variables override the file. Recreate the container after changing them. Destination fields default to empty strings.

| Field | Environment variable | Value |
| --- | --- | --- |
| DiscordWebhook | ASF_NOTIFIER_DISCORD_WEBHOOK | HTTPS discord.com webhook without query parameters |
| TelegramToken | ASF_NOTIFIER_TELEGRAM_TOKEN | Bot token from @BotFather |
| TelegramChatId | ASF_NOTIFIER_TELEGRAM_CHAT_ID | Chat ID as a string or @channel |
| NtfyUrl | ASF_NOTIFIER_NTFY_URL | Private HTTPS topic URL |
| NtfyToken | ASF_NOTIFIER_NTFY_TOKEN | Optional bearer token |

Create a webhook in a private Discord channel under **Edit Channel → Integrations → Webhooks**. Mentions are disabled. Replace exposed webhooks. For Telegram, start the bot in the chat or grant posting permission. Subscribe to the protected topic in ntfy.

Replace the example URL locally before use.

```json
{
  "Enabled": true,
  "DiscordMonitor": true,
  "DiscordWebhook": "https://discord.com/api/webhooks/ID/TOKEN",
  "Events": ["Connection", "Farming", "Cards", "Offers", "Licenses", "Errors", "Updates"]
}
```

Both switches default to true. Disabling Enabled also blocks tests. Omitting Events selects all events. An empty array suppresses normal alerts.

## Discord monitor

One unpinned message shows all bots, plugins, versions and a timestamp. It refreshes roughly every minute and after connection changes. Green means current or newer, yellow means an update exists, red means a check failed and white means unknown or unchecked. The timestamp stops changing when ASF stops. Disabling DiscordMonitor leaves existing posts intact.

Use one writer per webhook and state file. Keep `ASF-Notifier.<Webhook-ID>.message-id` in the configuration directory. Error 10008 triggers replacement. If the file contains `pending`, check Discord first. Save the existing numeric message ID or remove the file only if no message was created. Then run `notifier refresh`.

## Commands

| Command | Access | Result |
| --- | --- | --- |
| `notifier preview` | Master | Show status locally |
| `notifier status` | Master | Show version, destinations, queue and last result |
| `notifier updates` | Master | Check releases and notify if Updates is selected |
| `notifier refresh` | Owner | Create or refresh the Discord message |
| `notifier test` | Owner | Send a test to all active destinations |
| `notifier reload` | Owner | Reload the file, keeping valid settings on failure |

## Events and delivery limits

- **Connection, Farming, Cards** cover sign-ins, reconnects, disconnects, completed farming runs and gains in regular or foil cards. The first successful inventory read sets the baseline. Trades can count and cards removed before a check can be missed. A stopped container cannot report its own outage.
- **Offers, Licenses, Errors** use [ASFFreeGames 2.9.0.0](https://github.com/Exadious/ASFFreeGames/releases/tag/v2.9.0.0) info logs for candidate counts, confirmed grants and failures or empty grants. Previewing offers does not trigger collection alerts. Changed or suppressed logs can cause gaps. Retries may later succeed.
- **Updates** checks loaded ASF-Notifier, ASFFreeGames and ASF-Scheduler versions after about two minutes and every twelve hours thereafter. The monitor still checks versions when separate update alerts are off. ASF controls installation.

Destinations receive bot or logger names and selected event data. The in-memory queue holds about 256 messages and may lose pending entries on restart or reload. HTTP 429 and 5xx responses permit one retry for waits up to ten seconds. Duplicate offer, license and error alerts are suppressed for five minutes and updates for a day.

## Build and tests

Use the .NET 11 SDK. Extract ASF 7.0.0.12 to `artifacts/asf` or set `AsfDir` to its binary directory.

```sh
dotnet build src -c Release
dotnet run --project tests -c Release
```

Tests simulate HTTP receivers. Install only `src/bin/Release/net11.0/ASF-Notifier.dll`. ASF supplies the dependencies.

[Discord Webhooks](https://docs.discord.com/developers/resources/webhook) · [Telegram Bot API](https://core.telegram.org/bots/api#sendmessage) · [ntfy](https://docs.ntfy.sh/publish/)

## Contributors

Exadious

<div align="center">

EXADIOUS

BUILDING TOOLS. CREATING EXPERIENCES.

Made with passion by Exadious.

</div>
