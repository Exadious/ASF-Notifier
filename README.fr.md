<div align="center">
  <img src="docs/brand/exadious.png" width="136" alt="Exadious">
  <h1>ASF-Notifier</h1>
  <hr width="85%">
  <p>Recevez les événements de vos bots ASF sur Discord, Telegram ou ntfy.</p>
  <p>
    <img alt="Release 1.1.0.0" src="https://img.shields.io/badge/Release-1.1.0.0-E8212B?style=for-the-badge&amp;labelColor=1B191A">
    <img alt="ASF 7" src="https://img.shields.io/badge/ASF-7-242122?style=for-the-badge&amp;labelColor=B81721">
    <img alt=".NET 11" src="https://img.shields.io/badge/.NET-11-E8212B?style=for-the-badge&amp;labelColor=1B191A">
  </p>
  <p><a href="https://github.com/Exadious/ASF-Notifier/releases/download/1.1.0.0/ASF-Notifier.zip">Télécharger</a> · <a href="https://github.com/Exadious/ASF-Notifier/releases/tag/1.1.0.0">Notes de version</a> · <a href="CHANGELOG.md">Historique</a></p>
  <p><a href="README.md">English</a> · <a href="README.de.md">Deutsch</a> · <strong>Français</strong> · <a href="README.ru.md">Русский</a></p>
</div>

## À propos du projet

Les administrateurs de plusieurs bots ArchiSteamFarm peuvent suivre leurs connexions dans un seul message Discord. En cas de déconnexion, une alerte distincte peut parvenir à chaque destination configurée.

## Fonctionnalités

<p align="left">
  <img width="367" src="docs/features/fr/screen.svg" alt="ASF Monitor — Suivez les bots et les plugins dans Discord.">&nbsp;&nbsp; <img width="367" src="docs/features/fr/message.svg" alt="Notifications — Choisissez les événements pour toutes les cibles."></p>

<p align="left">
  <img width="367" src="docs/features/fr/check.svg" alt="Licences Steam — Suivez les ajouts confirmés par ASFFreeGames.">&nbsp;&nbsp; <img width="367" src="docs/features/fr/search.svg" alt="Versions — Vérifiez les mises à jour de trois plugins Exadious."></p>

## Démarrage rapide

1. Arrêtez ASF 7. Extrayez le ZIP dans `plugins/ASF-Notifier/` et vérifiez qu’il existe une seule copie de `ASF-Notifier.dll`.

2. Copiez [le modèle](ASF-Notifier.example.json.config) vers `config/ASF-Notifier.json.config` à côté de `ASF.json`. Conservez l’extension finale. Sous Docker, montez ce dossier en écriture sur un volume persistant.

3. Configurez au moins une destination. Réservez l’accès au compte ASF et excluez les secrets de Git et des sauvegardes publiques. Démarrez ASF et vérifiez `notifier status`. Le propriétaire peut envoyer un vrai message à toutes les destinations avec `notifier test`.

## Configuration

Les variables d’environnement ont priorité sur les champs du fichier, vides par défaut pour les destinations. Recréez le conteneur après modification des variables.

| Élément | Description |
| --- | --- |
| `DiscordWebhook` | ASF_NOTIFIER_DISCORD_WEBHOOK — URL HTTPS discord.com sans paramètres |
| `TelegramToken` | ASF_NOTIFIER_TELEGRAM_TOKEN — jeton de @BotFather |
| `TelegramChatId` | ASF_NOTIFIER_TELEGRAM_CHAT_ID — identifiant en texte ou @canal |
| `NtfyUrl` | ASF_NOTIFIER_NTFY_URL — URL HTTPS du sujet privé |
| `NtfyToken` | ASF_NOTIFIER_NTFY_TOKEN — jeton Bearer facultatif |

Créez un webhook dans les intégrations d’un canal Discord privé. Les mentions sont désactivées. Remplacez tout webhook divulgué. Dans Telegram, démarrez le bot ou accordez-lui le droit de publier. Dans ntfy, abonnez-vous au sujet protégé. Remplacez l’URL ci-dessous localement.

~~~json
{
  "Enabled": true,
  "DiscordMonitor": true,
  "DiscordWebhook": "https://discord.com/api/webhooks/ID/TOKEN",
  "Events": ["Connection", "Farming", "Cards", "Offers", "Licenses", "Errors", "Updates"]
}
~~~

Les deux options sont actives par défaut. `Enabled` à false bloque aussi les tests. Sans `Events`, tous les événements sont actifs. `[]` supprime les notifications ordinaires.

## Suivi Discord

Un message non épinglé affiche tous les bots, les plugins, les versions et l’heure du dernier relevé. Il est actualisé environ chaque minute et après les changements de connexion. Vert signifie à jour, jaune indique une mise à jour, rouge une erreur et blanc un état inconnu. À l’arrêt d’ASF, l’heure reste figée. Désactiver `DiscordMonitor` conserve les messages existants.

Une seule instance doit écrire dans `ASF-Notifier.<Webhook-ID>.message-id` par webhook dans le dossier de configuration. L’erreur 10008 entraîne la recréation du message. Si le fichier contient `pending`, vérifiez Discord. Inscrivez l’identifiant numérique du message existant ou supprimez le fichier uniquement si aucun message n’a été créé. Exécutez `notifier refresh`.

## Commandes

| Élément | Description |
| --- | --- |
| `notifier preview` | Master — aperçu local |
| `notifier status` | Master — version, destinations, file et dernier résultat |
| `notifier updates` | Master — vérifier les versions et signaler les nouveautés si Updates est actif |
| `notifier refresh` | Owner — créer ou actualiser le message |
| `notifier test` | Owner — tester toutes les destinations |
| `notifier reload` | Owner — relire le fichier et conserver les réglages valides en cas d’erreur |

## Événements et limites

**Connection, Farming, Cards** signalent les connexions, reconnexions, déconnexions, fins de collecte et nouvelles cartes ordinaires ou brillantes. Le premier inventaire réussi sert de référence. Les échanges peuvent compter et les cartes retirées avant la vérification peuvent manquer. Un conteneur arrêté ne peut pas signaler sa propre panne.

**Offers, Licenses, Errors** utilisent les journaux de [ASFFreeGames 2.9.0.0](https://github.com/Exadious/ASFFreeGames/releases/tag/v2.9.0.0) pour les offres, licences confirmées et échecs ou attributions vides. Un aperçu ne déclenche aucune alerte. Un journal filtré ou modifié peut masquer des événements. Une nouvelle tentative peut réussir.

**Updates** vérifie ASF-Notifier, ASFFreeGames et ASF-Scheduler après deux minutes environ, puis toutes les douze heures. Le moniteur poursuit ces contrôles même sans alertes distinctes. ASF gère l’installation.

Les messages incluent les noms des bots ou des journaux et les événements choisis. La file en mémoire contient environ 256 messages et peut se vider au redémarrage ou au rechargement. Une seule nouvelle tentative est prévue pour HTTP 429 et 5xx si l’attente ne dépasse pas dix secondes. Les doublons sont filtrés cinq minutes pour les offres, licences et erreurs, et un jour pour les mises à jour.

## Compilation et tests

Avec le SDK .NET 11, extrayez ASF 7.0.0.12 dans `artifacts/asf` ou définissez `AsfDir` sur son dossier de binaires.

~~~sh
dotnet build src -c Release
dotnet run --project tests -c Release
~~~

Les tests simulent les destinataires HTTP. Installez uniquement `src/bin/Release/net11.0/ASF-Notifier.dll`. ASF fournit les dépendances.

[Discord Webhooks](https://docs.discord.com/developers/resources/webhook) · [Telegram Bot API](https://core.telegram.org/bots/api#sendmessage) · [ntfy](https://docs.ntfy.sh/publish/)

## Contributeurs

Exadious

<div align="center">

EXADIOUS

BUILDING TOOLS. CREATING EXPERIENCES.

Made with passion by Exadious.

</div>
