# HomeNet Manager

Application web ASP.NET WebForms (.aspx, C#, .NET Framework 4.7.2 ou plus). Elle centralise la gestion du réseau de la maison, avec une interface claire ou sombre organisée autour des appareils du réseau.

| Source | Connexion | Ce qu'on peut faire |
|---|---|---|
| **DHCP Windows Server** | PowerShell, module `DhcpServer` | Étendues et taux d'occupation, baux, réservations (création, modification, suppression), proposition d'une IP libre, suppression de bail, « Fixer l'IP » d'un bail en un clic |
| **AdGuard Home** | API REST `/control/*` | État, pause ou désactivation de la protection, statistiques, journal des requêtes, clients persistants par appareil (filtrage, parental, navigation sécurisée, recherche sécurisée, services bloqués, étiquettes, DNS amont), blocage total du DNS d'un appareil |
| **Livebox** | API sysbus `/ws` | Infos, WAN, Wi-Fi et Wi-Fi invité (on/off), redémarrage, liste des appareils (Wi-Fi ou filaire, signal), renommage, coupure ou rétablissement d'Internet par appareil |
| **Inventaire local** | `App_Data/inventaire.xml` | Nom convivial, catégorie, propriétaire, emplacement, notes, validation, date de première détection. Tout nouvel appareil est automatiquement marqué « Non validé » |

Les trois sources sont fusionnées par adresse MAC dans **Clients réseau**. Double-clic sur une ligne : la fiche de l'appareil s'ouvre, avec les onglets Général, DHCP, Filtrage DNS, Livebox et Journal DNS.

Le projet n'a aucune dépendance NuGet : il est de type « Site Web », compilé à la volée par IIS (`App_Code`, `CodeFile`), et le code est en C# 5, compatible avec le compilateur intégré au Framework.

## Installation (sur le Windows Server ou une machine du domaine)

1. **Prérequis**
   - IIS avec *ASP.NET 4.x* et *Authentification Windows* :
     `Install-WindowsFeature Web-Server, Web-Asp-Net45, Web-Windows-Auth, Web-Mgmt-Console`
   - Module PowerShell DHCP : déjà présent sur le serveur DHCP. Sur une autre machine :
     `Install-WindowsFeature RSAT-DHCP`
2. **Copie** : copier le dossier dans `C:\inetpub\HomeNet`.
3. **Site IIS** : créer un site ou une application qui pointe sur ce dossier, avec un pool .NET CLR v4.0 en mode intégré.
4. **Authentification** (Gestionnaire IIS → site → Authentification) : désactiver *Anonyme* et activer *Windows*.
   Le Web.config refuse les utilisateurs anonymes. Sans Active Directory, on se connecte avec un compte local du serveur (`NOMDUSERVEUR\utilisateur`). Pour limiter l'accès à un compte, remplacer `<deny users="?" />` par
   `<allow users="NOMDUSERVEUR\dorian" /><deny users="*" />`.
5. **Droits DHCP** : l'identité du pool d'applications interroge le serveur DHCP.
   - Le plus simple : faire tourner le pool sous un compte de service du domaine, membre du groupe **Administrateurs DHCP** (`DHCP Administrators`).
   - Si le site tourne sur le serveur DHCP lui-même avec `ApplicationPoolIdentity` : `Add-LocalGroupMember -Group "DHCP Administrators" -Member "IIS AppPool\HomeNet"`.
6. **Droits fichiers** : donner à l'identité du pool le droit de modification sur `App_Data` :
   `icacls "C:\inetpub\wwwroot\HomeNetManager\App_Data" /grant "IIS AppPool\NomDuPool:(OI)(CI)M"`
7. **Configuration** : renseigner `Web.config` → `<appSettings>` :

| Clé | Exemple | Rôle |
|---|---|---|
| `Dhcp.Server` | `localhost` | Nom du serveur DHCP (`localhost` si c'est la même machine) |
| `Dhcp.User` / `Dhcp.Password` | `GSLSRV01\\admin-dhcp` | Facultatif : compte utilisé pour piloter le DHCP via une session CIM (WinRM), si l'identité du pool IIS est refusée |
| `AdGuard.Url` / `User` / `Password` | `http://192.168.1.2:3000` | Interface web d'AdGuard Home |
| `Livebox.Url` / `Password` | `http://192.168.1.1` | Mot de passe admin de la Livebox |
| `Livebox.DevicesExpression` | `lan and not self` | Filtre sysbus des appareils, à ajuster selon le modèle |
| `Livebox.WanInterface` | `data` | Interface WAN de la Livebox dont on lit les compteurs pour la consommation (`veip0` sur certains modèles fibre) |
| `Usage.SampleSeconds` | `10` | Fréquence de relevé des compteurs de consommation (5 à 30 s) |
| `Wol.Broadcast` | `192.168.1.255` | Adresse de diffusion pour le Wake-on-LAN |
| `App.CacheSeconds` | `20` | Durée du cache des lectures (le bouton Actualiser le vide) |
| `*.Enabled` | `true` | Désactiver une source sans toucher au reste |

Pour éviter de laisser les mots de passe en clair, chiffrer la section après réglage :
`aspnet_regiis -pef "appSettings" "C:\inetpub\HomeNet"`

8. Ouvrir **Paramètres → Tester les connexions**.

## Bon à savoir

- **Fiche → AdGuard et Livebox** : enregistrer le nom d'une fiche le pousse aussi sur la Livebox ; il crée ou renomme le client persistant AdGuard de l'appareil (identifié par sa MAC, et par son IP fixe s'il en a une) et pose l'étiquette `device_*` correspondant à la catégorie. AdGuard Home doit tourner sur une machine du même réseau pour reconnaître les MAC via la table ARP.
- **MAC aléatoires** : iOS, Android et Windows utilisent par défaut une adresse « privée » par réseau Wi-Fi. Ces appareils sont signalés dans l'application. Désactive l'adresse privée sur ton réseau pour pouvoir les suivre.
- **Livebox** : l'API sysbus n'est pas documentée par Orange. Les appels utilisés sont ceux de l'interface web des Livebox 4, 5, 6 et 7. Le contrôle d'accès Internet (planificateur `ToD`) peut se comporter différemment selon le firmware.
- **Consommation Internet** : relevés des compteurs WAN de la Livebox toutes les 10 secondes (ils sont sur 32 bits et repartent à zéro toutes les ~34 s à 1 Gbit/s), historisés par heure, jour et mois dans `App_Data\conso.xml`, avec un débit en direct. Pour ne rater aucune mesure, régler le pool IIS en *Mode de démarrage : AlwaysRunning* et *Délai d'inactivité : 0*. Les périodes où l'application ne tournait pas ne peuvent pas être rattrapées : elles sont comptées comme « non mesurées ».
- **Synchroniser les noms** (page Appareils) : applique en une fois le nom de toutes les fiches nommées à AdGuard et à la Livebox.
- **Rapprocher des appareils** : dans la fiche, onglet Général, « Rattacher » regroupe plusieurs adresses MAC (Wi-Fi + Ethernet, ancienne adresse privée) sous un seul appareil ; « Détacher » les sépare à nouveau.
- **Thème** : clair, sombre ou système, au choix dans Paramètres → Affichage (mémorisé par navigateur).
- **Raccourcis** : clic sur un en-tête pour trier, ↑/↓ pour naviguer, Entrée ou double-clic pour ouvrir, Échap pour vider la recherche.

## Structure

```
App_Code/       services (DhcpService, AdGuardService, LiveboxService), fusion des clients, inventaire, utilitaires
Content/        homenet.css : thème de l'interface, fonts/ : polices Barlow et JetBrains Mono
Scripts/        homenet.js : tri, filtres, sélection, onglets, confirmations ; conso.js : débit en direct
Site.master     fenêtre, ruban, barre d'état
Default.aspx    tableau de bord
Clients.aspx    liste fusionnée et export CSV
Client.aspx     fiche appareil
Dhcp.aspx  AdGuard.aspx  Livebox.aspx  Parametres.aspx
```
