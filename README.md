# Infernal Warden

![Unity](https://img.shields.io/badge/Unity-2022.3.62f3-black?logo=unity)
![Language](https://img.shields.io/badge/Language-C%23-512BD4?logo=csharp)
![Genre](https://img.shields.io/badge/Genre-Decision%20%26%20Management-red)

**Infernal Warden** is a dark fantasy decision and management game set across six dungeon zones. Each day, inspect beings from the waiting list, assign them to suitable zones, manage chaos and temperature, and make choices that shape the story.

> **Project Status:** Development was put on hold at an early stage due to communication breakdowns with the employer.

## Screenshots

<p align="center">
  <img src="Assets/Recordings/MainMenu.jpg" alt="Infernal Warden main menu" width="49%">
  <img src="Assets/Recordings/Ingame1.jpg" alt="Infernal Warden in-game decision screen" width="49%">
</p>

<p align="center">
  <img src="Assets/Recordings/Map.jpg" alt="Infernal Warden dungeon map" width="49%">
  <img src="Assets/Recordings/Selection.jpg" alt="Dungeon and duration selection" width="49%">
</p>

<p align="center">
  <img src="Assets/Recordings/Book.jpg" alt="Infernal Warden book interface" width="49%">
</p>

## Gameplay

- Review beings supplied by the daily waiting list.
- Consider each being's best, acceptable, and forbidden zones.
- Place beings in **Ashpit, Aurum, Ashvault, Veles, Hush**, or **Tenebris**.
- Choose how many days a being should remain in a dungeon.
- Placement decisions affect **Chaos** and **Temperature** resources and influence the end-of-day report.
- Progress through daily routines, special lists, book pages, dialogues, and multiple ending videos.
- Reaching the chaos limit triggers the Chaos Ending.

## How to Play

Use **New Game**, **Resume**, or **Load** from the main menu. During gameplay:

1. Inspect the waiting being's appearance, information, and relationships.
2. Choose a suitable dungeon and stay duration.
3. Confirm the placement or reject the being.
4. Complete daily events and special objectives.
5. Review the end-of-day report and continue to the next day.

> The game is played with the mouse through Unity scenes and UI interactions.

## Setup

### Requirements

- [Unity Hub](https://unity.com/download)
- **Unity 2022.3.62f3** (LTS)
- A C#-compatible IDE, such as Visual Studio or JetBrains Rider

### Open the Project

```bash
git clone https://github.com/fatihkeless/infernalWardenDemo.git
cd infernalWardenDemo
```

Open this project folder in Unity Hub. Confirm that Unity **2022.3.62f3** is used.

Open either scene as the entry point:

- `Assets/Scenes/MainScene.unity`
- `Assets/Scenes/GameScene.unity`

Press **Play** in the Unity Editor to launch the game.

## Project Structure

```text
Assets/
├── Scenes/                 Unity scenes
├── Scripts/
│   ├── GameManager.cs      Main game flow
│   ├── DayManager.cs       Day transitions and end-of-day logic
│   ├── DungeonManager.cs   Dungeon, placement, and chaos systems
│   ├── EntityManager.cs    Entity pool and daily queue
│   ├── SaveLoadManager.cs  Save and load operations
│   ├── UIManager.cs        In-game interface
│   ├── DialogueManager.cs  Dialogue flow
│   ├── PauseManager.cs     Pause menu and save options
│   └── GameData/           ScriptableObjects and data models
├── Animation/              Character and UI animations
├── Prefabs/                Scene and entity prefabs
├── UI/                     Interface assets
├── Referance/              Reference assets
└── Recordings/             Gameplay screenshots
```

## Systems

| System | Responsibility |
| --- | --- |
| `GameManager` | Main flow, decisions, resume, and new-game states |
| `DayManager` | Daily routines, end-of-day processing, and Chaos Ending triggers |
| `DungeonManager` | Dungeon data, durations, placement calculations, and persistence |
| `EntityManager` | Daily entity queue and available entity pool |
| `SaveLoadManager` | JSON-based game-state persistence |
| `UIManager` | Entity panels, resource indicators, and events |
| `VideoManager` | Intro, ending, and special ending videos |
| `PauseManager` | Pause menu, loading, new game, and exit options |

## Save System

Save files are stored in a `Saves` folder under Unity's `Application.persistentDataPath`:

```text
Saves/
├── GameState.json
├── DungeonDatabase.json
└── EntityPool.json
```

The save folder can be opened through the helper in **Pause Manager**, or accessed at the platform-specific location:

- macOS: `~/Library/Application Support/<CompanyName>/<ProductName>/Saves`
- Windows: `%USERPROFILE%\AppData\LocalLow\<CompanyName>\<ProductName>\Saves`

## Development

Add or modify data using the existing ScriptableObject structures:

- Entity definitions: `Assets/Scripts/GameData/Entity.cs`
- Daily routines: `Assets/Scripts/GameData/DailyRout.cs`
- Dungeon and placement data: `Assets/Scripts/GameData/DungeonData.cs`
- Game state: `Assets/Scripts/GameData/GameState.cs`

After editing scripts, check the Unity Editor Console for compiler errors. Using Unity 2022.3 preserves compatibility with the existing `.unity` scenes.
