<p align="center">
  <img src="docs/banner.svg" alt="Puissance 4 — Godot, C# et Q-learning" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 8">
  <img src="https://img.shields.io/badge/C%23-12-239120?logo=csharp&logoColor=white" alt="C#">
  <img src="https://img.shields.io/badge/Godot-4.7%20.NET-478CBF?logo=godotengine&logoColor=white" alt="Godot 4.7 .NET">
  <img src="https://img.shields.io/badge/IA-Q--learning-F5C84C" alt="IA : Q-learning">
  <img src="https://img.shields.io/badge/cours-4RVJV%202026--2027-8A93A6" alt="Cours 4RVJV">
</p>

<p align="center">
  Un Puissance 4 dont <b>toutes les règles sont écrites en C# pur</b>, sans moteur,<br>
  affiché par <b>Godot</b> et par une <b>console</b>, avec un adversaire qui <b>apprend en jouant</b>.
</p>

<p align="center">
  <a href="#-aperçu">Aperçu</a> ·
  <a href="#-démarrage-rapide">Démarrage rapide</a> ·
  <a href="#-architecture">Architecture</a> ·
  <a href="#-lia">L'IA</a> ·
  <a href="#-structure-du-dépôt">Structure</a> ·
  <a href="#-équipe">Équipe</a>
</p>

---

## 🎮 Aperçu

### Dans Godot

<p align="center">
  <img src="docs/godot-demo.gif" alt="Une partie contre l'IA dans Godot : menu, choix de qui commence, partie et écran de fin" width="720">
</p>

### Dans la console

<p align="center">
  <img src="docs/console-vs-ia.gif" alt="Partie contre l'IA dans la console, avec les valeurs que l'IA donne à chaque colonne" width="720">
</p>

Avant chaque coup, la console affiche **la valeur que l'IA donne à chaque colonne**. La colonne choisie est entre crochets : on voit *pourquoi* elle joue là.

## ✨ Fonctionnalités

- 🧩 **Règles complètes** : gravité, tours, victoire sur les 4 axes, match nul, coups refusés.
- 🤖 **Un adversaire IA** entraîné par **Q-learning**, sauvegardé dans un fichier et rechargé par Godot.
- 🕹️ **Version Godot** : menu de départ, choix de qui commence, partie à deux ou contre l'IA, écran de fin, rejouer.
- 💻 **Version console** : jouer, **entraîner l'IA** avec suivi de progression, et voir ce que l'IA « pense ».
- 🧱 **Une seule logique pour tous les affichages** : Godot et la console utilisent exactement le même code de jeu.

## 🚀 Démarrage rapide

**Prérequis** : le [SDK .NET 8](https://dotnet.microsoft.com/download) (ou plus récent) et [Godot 4.7 .NET](https://godotengine.org/download) (la version *.NET*, avec C#).

### Jouer dans Godot

1. Ouvrir Godot .NET → **Importer** → `Affichage_Godot/connect-4/project.godot`.
2. Cliquer sur **Build** (le marteau, en haut à droite).
3. **F5** pour lancer.

Les modèles de l'IA sont déjà fournis dans `Affichage_Godot/connect-4/models/`.

### Jouer ou entraîner l'IA dans la console

```bash
dotnet run --project Console_Runner/Connect4.Console
```

```
=== Puissance 4 ===
  1. Joueur contre joueur
  2. Joueur contre IA
  3. Entraîner l'IA
  q. Quitter
```

Un modèle entraîné dans la console est rangé dans `bin/…/models/`. Pour l'utiliser dans Godot, il suffit de le copier dans `Affichage_Godot/connect-4/models/`.

## 🧱 Architecture

```mermaid
flowchart LR
    G["🕹️ Godot<br/><i>Affichage_Godot</i>"] --> C
    K["💻 Console<br/><i>Console_Runner</i>"] --> C
    C["🧩 Connect4.Core<br/><b>Game</b> · Board · WinChecker"] --> M
    M["🤖 Connect4.ML<br/>Q-learning"]
```

Trois règles guident tout le projet :

| Règle | Ce que ça veut dire |
|---|---|
| **Un sens unique** | Godot et la console ne connaissent que `Game`. Seul `Game` utilise le ML. Le ML ne connaît rien du jeu. |
| **Aucun affichage dans le Core** | Pas de couleur, pas de position à l'écran, pas de `Console.WriteLine` : chaque affichage choisit son rendu. |
| **Un seul point d'entrée** | Tout passe par `Game` : changer d'affichage ne touche jamais aux règles. |

<details>
<summary><b>L'API de <code>Game</code></b> (tout ce qu'un affichage a besoin de connaître)</summary>

```csharp
var game = new Game();                                         // deux humains, plateau 7 × 6
var game = new Game(7, 6, aiPlayer: CellPlayer.Player2,        // contre l'IA
                    trainAi: false, modelPath: "connect4_7x6.txt");

MoveResult r = game.Play(colonne);   // Ok, ColumnFull, InvalidColumn, GameOver, NotYourTurn
if (game.IsAiTurn) game.PlayAiTurn();

game.Board.GetCellContent(colonne, ligne);   // lecture seule (IReadOnlyBoard)
game.LastMove · game.State · game.Winner · game.Reset();
```

La ligne 0 du plateau est **en bas**. Un coup refusé n'est pas une erreur : `Play` renvoie un `MoveResult`, et chaque affichage choisit son message.
</details>

<details>
<summary><b>La scène Godot</b></summary>

```
Main (Control) ── Main.cs
├─ Center ─────────── la partie
│  ├─ Title · Status            (Label)
│  ├─ BoardFrame                (PanelContainer)
│  │  └─ Grid                   (GridContainer) → 42 × cell.tscn
│  └─ Replay · Menu             (Button)
├─ StartMenu ──────── menu de départ
│  └─ Qui commence ? · Jouer contre l'IA · Jouer à deux · Quitter
└─ EndMenu ────────── écran de fin, par-dessus le plateau
   └─ Résultat · Rejouer · Menu principal · Quitter
```

- `cell.tscn` est un `Button` rond, **instancié 42 fois** par le script. Son signal `Pressed` donne directement la colonne jouée.
- Les **conteneurs** placent tout : aucune position n'est écrite à la main.
- `Main.cs` ne fait que relier les nœuds au `Game` : créer la partie, brancher les signaux, recolorer les cases.
</details>

## 🤖 L'IA

L'IA utilise un **Q-learning tabulaire**. Elle garde une valeur pour chaque couple (position, colonne), et l'ajuste après chaque coup :

$$Q(s,a) \leftarrow Q(s,a) + \alpha \left[ r + \gamma \max_{a'} Q(s',a') - Q(s,a) \right]$$

- **Récompenses** : +1 en cas de victoire, −1 en cas de défaite, 0 sinon. Réglages : α = 0,2 ; γ = 0,95 ; ε = 0,1.
- **Un seul agent** : pendant l'entraînement, l'adversaire (aléatoire) fait partie de l'environnement.
- **Une position vue « de son côté »** : la même table sert pour jouer en premier ou en second.

<p align="center">
  <img src="docs/console-entrainement.gif" alt="Mode entraînement de la console : 300 000 parties sur le plateau 5 × 4" width="820">
</p>

**Résultats de l'entraînement enregistré ci-dessus** (plateau 5 × 4, 300 000 parties, évaluation sur 500 parties contre un joueur aléatoire) :

| | Avant | Après |
|---|---:|---:|
| Victoires | 62,6 % | **87,8 %** |
| Défaites | 33,4 % | **1,6 %** |
| Positions connues | 0 | 112 562 |

Le modèle fourni pour le plateau classique 7 × 6 connaît **135 429 positions**.

> **Limite assumée :** l'IA a appris contre un adversaire aléatoire. Elle bat facilement un joueur distrait, mais un humain attentif peut la battre.

## 📁 Structure du dépôt

```
Godot_AI_Project/
├── Solution_Core/
│   ├── Connect4.Core/      Règles du jeu + Game (point d'entrée)       .NET 8
│   └── Connect4.ML/        Q-learning : Init, Train, Predict, Load    .NET 8
├── Console_Runner/
│   └── Connect4.Console/   Version console : jouer, entraîner         .NET 8
├── Affichage_Godot/
│   └── connect-4/          Version Godot (scènes, Main.cs, modèles)   Godot 4.7 .NET
└── docs/                   Images et GIFs du README
```

## 👥 Équipe

Projet réalisé par **Stéphane VELLA** et **Aymeric Dieudonné** dans le cadre du cours **Godot** de la formation 4RVJV (2026-2027).
