<div align="center">
  <img src="docs/brand/exadious.png" width="136" alt="Exadious">
  <h1>ASF-Notifier</h1>
  <hr width="85%">
  <p>Получайте уведомления ботов ASF в Discord, Telegram или ntfy.</p>
  <p>
    <img alt="Release 1.1.0.0" src="https://img.shields.io/badge/Release-1.1.0.0-E8212B?style=for-the-badge&amp;labelColor=1B191A">
    <img alt="ASF 7" src="https://img.shields.io/badge/ASF-7-242122?style=for-the-badge&amp;labelColor=B81721">
    <img alt=".NET 11" src="https://img.shields.io/badge/.NET-11-E8212B?style=for-the-badge&amp;labelColor=1B191A">
  </p>
  <p><a href="https://github.com/Exadious/ASF-Notifier/releases/download/1.1.0.0/ASF-Notifier.zip">Скачать</a> · <a href="https://github.com/Exadious/ASF-Notifier/releases/tag/1.1.0.0">Описание версии</a> · <a href="CHANGELOG.md">История изменений</a></p>
  <p><a href="README.md">English</a> · <a href="README.de.md">Deutsch</a> · <a href="README.fr.md">Français</a> · <strong>Русский</strong></p>
</div>

## О проекте

Владельцы нескольких ботов ArchiSteamFarm могут следить за подключениями в одном сообщении Discord. При отключении бота отдельное уведомление может прийти во все настроенные каналы.

## Возможности

<p align="left">
  <img width="367" src="docs/features/ru/screen.svg" alt="ASF Monitor — Следите за ботами и плагинами в Discord.">&nbsp;&nbsp; <img width="367" src="docs/features/ru/message.svg" alt="Уведомления — Выберите общие события для всех каналов."></p>

<p align="left">
  <img width="367" src="docs/features/ru/check.svg" alt="Лицензии Steam — Отслеживайте подтверждения ASFFreeGames.">&nbsp;&nbsp; <img width="367" src="docs/features/ru/search.svg" alt="Версии — Проверяйте обновления трёх плагинов Exadious."></p>

## Быстрый старт

1. Остановите ASF 7, распакуйте ZIP в `plugins/ASF-Notifier/` и убедитесь, что есть только одна копия `ASF-Notifier.dll`.

2. Скопируйте [пример](ASF-Notifier.example.json.config) в `config/ASF-Notifier.json.config` рядом с `ASF.json`. Сохраните расширение .config. В Docker подключите постоянный том с правом записи.

3. Настройте хотя бы один канал. Разрешите доступ только учётной записи ASF и исключите секреты из Git и общедоступных копий. Запустите ASF и проверьте `notifier status`. Владелец может отправить реальное сообщение во все каналы командой `notifier test`.

## Настройка

Переменные окружения имеют приоритет над полями файла. По умолчанию поля каналов пусты. После изменения переменных пересоздайте контейнер.

| Параметр | Описание |
| --- | --- |
| `DiscordWebhook` | ASF_NOTIFIER_DISCORD_WEBHOOK — HTTPS-адрес discord.com без параметров |
| `TelegramToken` | ASF_NOTIFIER_TELEGRAM_TOKEN — токен от @BotFather |
| `TelegramChatId` | ASF_NOTIFIER_TELEGRAM_CHAT_ID — ID чата строкой или @канал |
| `NtfyUrl` | ASF_NOTIFIER_NTFY_URL — HTTPS-адрес закрытой темы |
| `NtfyToken` | ASF_NOTIFIER_NTFY_TOKEN — необязательный токен Bearer |

Создайте вебхук в настройках интеграций закрытого канала Discord. Упоминания отключены. Замените скомпрометированный вебхук. В Telegram запустите бота или разрешите публикацию. В ntfy подпишитесь на закрытую тему. Замените адрес в примере локально.

~~~json
{
  "Enabled": true,
  "DiscordMonitor": true,
  "DiscordWebhook": "https://discord.com/api/webhooks/ID/TOKEN",
  "Events": ["Connection", "Farming", "Cards", "Offers", "Licenses", "Errors", "Updates"]
}
~~~

Оба переключателя по умолчанию включены. `Enabled` со значением false отключает и тесты. Без `Events` выбраны все события. `[]` отключает обычные уведомления.

## Мониторинг Discord

В одном незакреплённом сообщении видны боты, плагины, версии и время проверки. Оно обновляется примерно раз в минуту и при изменении подключения. Зелёный означает актуальную версию, жёлтый — наличие обновления, красный — ошибку, белый — неизвестное состояние. После остановки ASF время не меняется. Отключение `DiscordMonitor` сохраняет прежние сообщения.

Для каждого вебхука только один экземпляр должен записывать `ASF-Notifier.<Webhook-ID>.message-id` в каталоге настроек. При ошибке 10008 сообщение создаётся заново. Если в файле указано `pending`, проверьте Discord. Впишите числовой ID сообщения или удалите файл, только если сообщения нет. Выполните `notifier refresh`.

## Команды

| Параметр | Описание |
| --- | --- |
| `notifier preview` | Master — локальный просмотр |
| `notifier status` | Master — версия, каналы, очередь и последний результат |
| `notifier updates` | Master — проверить версии и сообщить об обновлениях при включённом Updates |
| `notifier refresh` | Owner — создать или обновить сообщение |
| `notifier test` | Owner — проверить все каналы |
| `notifier reload` | Owner — перечитать файл и сохранить рабочие настройки при ошибке |

## События и ограничения

**Connection, Farming, Cards** сообщают о подключениях, повторных входах, отключениях, завершении фарма и новых обычных или металлических карточках. Первая успешная проверка инвентаря даёт исходное состояние. Обмены могут учитываться, а удалённые до проверки карты — пропускаться. Остановленный контейнер не сообщит о собственном сбое.

**Offers, Licenses, Errors** читают журнал [ASFFreeGames 2.9.0.0](https://github.com/Exadious/ASFFreeGames/releases/tag/v2.9.0.0) и сообщают о предложениях, подтверждённых лицензиях, ошибках и пустых выдачах. Предпросмотр не создаёт уведомлений. Изменённый или скрытый журнал может привести к пропускам. Повторная попытка может пройти успешно.

**Updates** проверяет ASF-Notifier, ASFFreeGames и ASF-Scheduler примерно через две минуты, затем каждые 12 часов. Монитор продолжает проверку без отдельных оповещений. Установкой управляет ASF.

Передаются имена ботов или источников журнала и выбранные события. Очередь в памяти вмещает около 256 сообщений и может очиститься при перезапуске или перечитывании настроек. Для HTTP 429 и 5xx возможен один повтор при ожидании до десяти секунд. Повторы предложений, лицензий и ошибок скрываются пять минут, обновлений — сутки.

## Сборка и тесты

Установите .NET 11 SDK и распакуйте ASF 7.0.0.12 в `artifacts/asf` или укажите каталог с файлами ASF в `AsfDir`.

~~~sh
dotnet build src -c Release
dotnet run --project tests -c Release
~~~

Тесты имитируют HTTP-получателей. Устанавливайте только `src/bin/Release/net11.0/ASF-Notifier.dll`. Зависимости предоставляет ASF.

[Discord Webhooks](https://docs.discord.com/developers/resources/webhook) · [Telegram Bot API](https://core.telegram.org/bots/api#sendmessage) · [ntfy](https://docs.ntfy.sh/publish/)

## Участники

Exadious

<div align="center">

EXADIOUS

BUILDING TOOLS. CREATING EXPERIENCES.

Made with passion by Exadious.

</div>
