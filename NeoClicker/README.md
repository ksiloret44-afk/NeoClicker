# 🌌 NeoClicker

[![Platform](https://img.shields.io/badge/platform-Windows-blue.svg?style=flat-square)](https://www.microsoft.com/windows)
[![Framework](https://img.shields.io/badge/framework-.NET%208%20WPF-purple.svg?style=flat-square)](https://dotnet.microsoft.com/download)
[![UI Library](https://img.shields.io/badge/UI-WPF%20UI%20v4-blueviolet.svg?style=flat-square)](https://github.com/lepoco/wpfui)
[![License](https://img.shields.io/badge/license-MIT-green.svg?style=flat-square)](LICENSE)

**NeoClicker** est un auto-clicker haut de gamme pour Windows, conçu pour offrir une précision extrême tout en arborant une interface sombre moderne inspirée des thèmes cyberpunk/neon et Fluent UI. Il est conçu pour remplacer les outils obsolètes comme *OP Auto Clicker* avec une touche de modernité et de discrétion.

<p align="center">
  <img src="logo.png" alt="NeoClicker Logo" width="180px" style="border-radius: 20px; box-shadow: 0 8px 24px rgba(137, 180, 250, 0.3);"/>
</p>

---

## ✨ Fonctionnalités clés

* **🎨 Design Cyberpunk & Fluent UI** : Une esthétique sombre basée sur la palette *Catppuccin Mocha*, rehaussée de bordures néons lumineuses et d'animations de transition fluides.
* **⚡ Moteur de clic haute précision** : Permet de descendre jusqu'à **1 milliseconde** d'intervalle entre les clics grâce à un thread dédié de haute priorité et un chronomètre haute résolution (`Stopwatch` hybride).
* **🕵️‍♂️ Humanisation du délai (Anti-Détection)** : Ajoute une fluctuation de temps aléatoire ajustable (ex: ±15 ms) pour simuler des clics humains et éviter les détections anti-triche basiques.
* **🎯 Viseur de coordonnées physique** : Un outil de ciblage intuitif en plein écran pour capturer instantanément les coordonnées X/Y exactes de votre écran.
* **⌨️ Enregistreur de raccourcis globaux** : Démarrez ou arrêtez le clic de n'importe où (par défaut avec la touche **F6**). Le raccourci est entièrement personnalisable d'une simple touche.
* **🔇 Réduction discrète (System Tray)** : Lorsque vous cliquez sur la croix, l'application se réduit silencieusement dans la barre des tâches. Les raccourcis clavier restent actifs en arrière-plan.
* **📊 Compteur de statistiques** : Un compteur en temps réel pour suivre votre nombre total de clics.
* **📦 Installateur automatique & Désinstallateur intégrés** : Un package d'installation complet (`NeoClicker_Setup.exe`) au niveau utilisateur, sans demande de droits administrateur (UAC), avec désinstallation propre depuis les paramètres Windows.

---

## 📸 Aperçu de l'interface

* **Thème Sombre Premium** : Palette violet/bleu nuit avec reflets néons.
* **Bouton d'Action Réactif** : Rétroéclairage néon bleu/violet au repos, passant au rouge/corail vif lorsque le clic automatique est en cours.
* **Zone de Notification** : Menu contextuel moderne au clic droit sur l'icône de notification Windows pour restaurer ou quitter proprement.

---

## 🛠️ Installation

1. Téléchargez la dernière version de **`NeoClicker_Setup.exe`**.
2. Lancez l'installateur. L'application s'installera dans votre dossier utilisateur `%localappdata%\Programs\NeoClicker` (aucune élévation administrateur UAC requise).
3. Cochez "Créer un raccourci sur le Bureau" pour un accès rapide.
4. Lancez et profitez de l'outil !

Pour désinstaller, rendez-vous simplement dans les **Paramètres de Windows > Applications > Applications installées**, recherchez **NeoClicker** et cliquez sur **Désinstaller**.

---

## ⌨️ Raccourcis par défaut

* **F6** : Démarrer / Arrêter le clic automatique (personnalisable dans les paramètres).
* **Échap** : Quitter le mode "Viser" lors de la capture de coordonnées.

---

## 💻 Technologies utilisées

* **Langage** : C# 12
* **Framework** : .NET 8.0 (WPF)
* **Design & UI** : [WPF-UI](https://github.com/lepoco/wpfui) par Leszek Pomian (thème Fluent Dark & contrôles modernes)
* **Système de notification** : Windows Forms `NotifyIcon` intégré nativement sans bibliothèques tierces.
* **Interactions Windows** : Appels P/Invoke système Win32 (`user32.dll` pour `SendInput` et les raccourcis globaux).

---

## 🚀 Compiler le projet depuis les sources

### Prérequis
* SDK .NET 8.0 ou supérieur
* Visual Studio 2022 ou VS Code

### Instructions

1. Clonez le dépôt :
   ```bash
   git clone https://github.com/votre-username/NeoClicker.git
   cd NeoClicker
   ```

2. Restaurez les dépendances et compilez le projet principal :
   ```bash
   dotnet build -c Release
   ```

3. Publiez l'application sous forme de fichier unique autonome pour Windows x64 :
   ```bash
   dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishReadyToRun=true -p:IncludeNativeLibrariesForSelfExtract=true
   ```

---

## 📄 Licence

Ce projet est sous licence MIT. Voir le fichier [LICENSE](LICENSE) pour plus de détails.
