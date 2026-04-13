# SMSModTemplate — Starmaker Story BepInEx Mod Template

A ready-to-go template for creating [BepInEx 5](https://github.com/BepInEx/BepInEx) mods for **Starmaker Story**, a Unity-based visual novel. Clone this repo, copy the game DLLs into the `Libraries/` folder, and start coding.

> **What is BepInEx?** BepInEx (Unity Mod Framework) is a **third-party modloader** — it is not included with the game. You must download and install it into your Starmaker Story game folder before you can load any mods. See [Prerequisites](#prerequisites) for the recommended version and install instructions.

---

## Table of Contents

- [Prerequisites](#prerequisites)
- [Quick Start](#quick-start)
- [Project Structure](#project-structure)
- [Setting Up Libraries](#setting-up-libraries)
- [Building Your Mod](#building-your-mod)
- [Deploying to the Game](#deploying-to-the-game)
- [How the Mod Architecture Works](#how-the-mod-architecture-works)
- [Key Game Concepts](#key-game-concepts)
- [Common Modding Patterns](#common-modding-patterns)
  - [Finding GameObjects](#finding-gameobjects)
  - [Using Reflection](#using-reflection)
  - [Harmony Patching](#harmony-patching)
  - [Loading Custom Assets](#loading-custom-assets)
  - [Working with GameCreator](#working-with-gamecreator)
- [Using AI for Development](#using-ai-for-development)
- [Customizing the Template](#customizing-the-template)
- [Creating Art Assets](#creating-art-assets)
  - [Overview of the Workflow](#overview-of-the-workflow)
  - [Step 1 — Train a LoRA on the Game's Art Style](#step-1--train-a-lora-on-the-games-art-style)
  - [Step 2 — Generate Images with Stable Diffusion](#step-2--generate-images-with-stable-diffusion)
  - [Step 3 — Remove the Background](#step-3--remove-the-background)
  - [Step 4 — Compose the Scene](#step-4--compose-the-scene)
  - [Step 5 — Pixelize the Image](#step-5--pixelize-the-image)
  - [Step 6 — Final Touch-Up](#step-6--final-touch-up)
  - [Art Pipeline Tools Summary](#art-pipeline-tools-summary)
- [Troubleshooting](#troubleshooting)
- [Existing SMS Mods (Examples)](#existing-sms-mods-examples)
- [Resources](#resources)

---

## Prerequisites

| Requirement | Version | Notes |
|-------------|---------|-------|
| **Starmaker Story** | 1.6b+ | You need a copy of the game to extract DLLs |
| **BepInEx 5** | **5.4.23.3** | Third-party modloader — must be [downloaded](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3) and installed into the game folder ([install guide](https://docs.bepinex.dev/articles/user_guide/installation/index.html)) |
| **Visual Studio** | 2019+ | Community edition is free; VS 2022 recommended |
| **.NET Framework** | 4.7.2 | Targeting SDK (included with Visual Studio) |

> **VS Code:** This template uses an old-style .NET Framework `.csproj` (not SDK-style). It works best with **Visual Studio** (full IDE). VS Code with the C# Dev Kit extension can provide IntelliSense and build support, but you still need the .NET Framework 4.7.2 targeting pack and MSBuild installed (typically via the Visual Studio Build Tools).

> **⚠️ BepInEx version note:** Use version **5.4.23.3** specifically. BepInEx 6.x is **not compatible** — it is a pre-release targeting a different runtime and will not load BepInEx 5 plugins.

> **Note:** This template targets .NET Framework 4.7.2 for maximum compatibility. Some SMS mods use 4.8 — you can change `<TargetFrameworkVersion>` in the `.csproj` if needed.

---

## Quick Start

### 1. Clone / Download
```bash
git clone https://github.com/your-username/SMSModTemplate.git
cd SMSModTemplate
```

### 2. Copy Game DLLs
Copy the required DLL files into the `Libraries/` folder. The `.csproj` already has `<Reference>` entries with `<HintPath>` pointing to `..\Libraries\` for every DLL the template needs — so copying the files there is all it takes for Visual Studio to resolve them.

See [Setting Up Libraries](#setting-up-libraries) for details.

**Quick version (PowerShell):**
```powershell
$gamePath = "C:\Games\Starmaker Story"  # <-- Change this!

# Copies ALL managed DLLs (easiest) — includes Unity, GameCreator, etc.
Copy-Item "$gamePath\Starmaker Story_Data\Managed\*.dll" ".\Libraries\" -Force

# Also copy BepInEx framework DLLs (installed separately into the game folder)
Copy-Item "$gamePath\BepInEx\core\BepInEx.dll" ".\Libraries\" -Force
Copy-Item "$gamePath\BepInEx\core\0Harmony.dll" ".\Libraries\" -Force
```

### 3. Open in Visual Studio
Open `SMSModTemplate.sln` in Visual Studio. The solution should build with no errors once the DLLs are in place.

### 4. Rename Your Mod
Search and replace these values across the project:

| Find | Replace With | Where |
|------|-------------|-------|
| `SMSModTemplate` | `YourModName` | Everywhere (.sln, .csproj, .cs, folder names) |
| `yourname.starmakerstory.smsmodtemplate.core` | `yourname.starmakerstory.yourmod.core` | Core.cs |
| `yourname.starmakerstory.smsmodtemplate.debug` | `yourname.starmakerstory.yourmod.debug` | Debugging.cs |
| `My SMS Mod` | `Your Mod Display Name` | Core.cs |

### 5. Build
Press **Ctrl+Shift+B** in Visual Studio (or Build → Build Solution). Your mod DLL will appear in `SMSModTemplate\bin\Debug\` (or `bin\Release\`).

### 6. Deploy
Copy the built `.dll` file to your game's `BepInEx\plugins\` folder:
```
<Starmaker Story>\BepInEx\plugins\YourModName.dll
```

### 7. Run the Game
Launch Starmaker Story. Check `BepInEx\LogOutput.log` to verify your mod loaded.

---

## Project Structure

```
SMSModTemplate/
├── SMSModTemplate.sln              # Visual Studio solution file
├── .gitignore                       # Ignores DLLs, build output, VS cache
├── README.md                        # This file
│
├── Libraries/                       # Game DLLs (not committed to git)
│   ├── README.md                    # Instructions for populating this folder
│   ├── .gitignore                   # Prevents DLLs from being committed
│   └── .gitkeep                     # Keeps the folder in git
│
└── SMSModTemplate/                  # Main project folder
    ├── SMSModTemplate.csproj        # MSBuild project file (references, build config)
    ├── SMSModTemplate.csproj.user   # User-specific build settings
    ├── Core.cs                      # Main plugin entry point
    ├── Debugging.cs                 # Debug utilities (optional, remove for release)
    │
    ├── Properties/
    │   └── AssemblyInfo.cs          # Assembly metadata (version, GUID, etc.)
    │
    └── ReferenceClasses/            # Decompiled game classes (NOT compiled)
        ├── README.md                # Explanation of reference classes
        ├── CoreGameScene_Hierarchy_1.8E.txt  # Full CoreGameScene object tree
        ├── GameStart_Hierarchy_1.8E.txt      # Full GameStart object tree
        ├── Args.cs                  # GameCreator argument passing
        ├── Content.cs               # Dialogue tree content structure
        ├── Dialogue.cs              # Dialogue MonoBehaviour
        ├── DialogueUI.cs            # Dialogue UI rendering
        ├── Node.cs                  # Individual dialogue node
        ├── NodeTypeChoice.cs        # Player choice branching
        ├── NodeTypeRandom.cs        # Random child selection
        ├── NodeTypeText.cs          # Simple text display
        ├── Story.cs                 # Story playback controller
        └── Visits.cs                # Visited node/tag tracking
```

---

## Setting Up Libraries

Your mod needs to reference the game's DLL files to compile. These are proprietary and cannot be distributed — you must copy them from your own game installation.

### Where to Find Them

| DLL Source | Path |
|-----------|------|
| **Game assemblies** | `<Starmaker Story>\Starmaker Story_Data\Managed\` |
| **BepInEx core** | `<Starmaker Story>\BepInEx\core\` |

### How References Work

The `.csproj` file contains `<Reference>` entries with `<HintPath>..\Libraries\SomeDLL.dll</HintPath>` for every DLL the template needs. When you copy a DLL into `Libraries/`, Visual Studio (or MSBuild) resolves it automatically via the HintPath — no extra configuration needed.

> **Important:** Simply placing a DLL in `Libraries/` does **not** automatically make it a reference. Only DLLs that have a matching `<Reference>` entry in the `.csproj` are used by the compiler. If you add `using` statements for new namespaces from other game DLLs, you'll need to add a corresponding `<Reference>` entry in the `.csproj`.

### Required DLLs

The template's `.csproj` references ~30 DLLs. All of them must be present in `Libraries/` for the project to compile:

**From BepInEx** (`<Starmaker Story>\BepInEx\core\`):
- `BepInEx.dll`
- `0Harmony.dll`

**From the game** (`<Starmaker Story>\Starmaker Story_Data\Managed\`):
- `Assembly-CSharp.dll` — the game's own compiled code
- `GameCreator.Runtime.Core.dll` — GameCreator framework (also contains Variables and VisualScripting namespaces)
- `GameCreator.Runtime.Dialogue.dll` — dialogue system
- `GameCreator.Runtime.Quests.dll` — quest system
- `Unity.TextMeshPro.dll` — text rendering
- `Unity.InputSystem.dll`, `Unity.InputSystem.ForUI.dll` — input handling
- `UnityEngine.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.UI.dll` — Unity core
- ~18 additional Unity module DLLs (Physics, Audio, Sprites, etc.)

**Easiest approach:** Copy **all** `.dll` files from `Starmaker Story_Data\Managed\` plus the two BepInEx core DLLs into `Libraries/`. This covers every reference in the `.csproj` and ensures nothing is missing.

See [`Libraries/README.md`](Libraries/README.md) for the full list and a PowerShell setup script.

---

## Building Your Mod

### From Visual Studio
1. Open `SMSModTemplate.sln`
2. Select **Debug** or **Release** configuration
3. Build → Build Solution (Ctrl+Shift+B)
4. Output: `SMSModTemplate\bin\Debug\SMSModTemplate.dll` (or `bin\Release\`)

### Direct-to-Game Deployment
For faster iteration, you can configure Debug builds to output directly to your BepInEx plugins folder. Edit the `.csproj` and change the Debug `OutputPath`:

```xml
<PropertyGroup Condition=" '$(Configuration)|$(Platform)' == 'Debug|AnyCPU' ">
  <OutputPath>C:\Games\Starmaker Story\BepInEx\plugins\</OutputPath>
  ...
</PropertyGroup>
```

This way, every Debug build automatically deploys the mod.

---

## Deploying to the Game

### Manual Deployment
1. Build your mod (see above)
2. Copy the `.dll` from `bin\Debug\` or `bin\Release\` to:
   ```
   <Starmaker Story>\BepInEx\plugins\YourModName.dll
   ```
3. Launch the game

### Verifying It Works
1. Run the game
2. Open `<Starmaker Story>\BepInEx\LogOutput.log`
3. Look for your mod's log messages:
   ```
   [Info   :   BepInEx] Loading [My SMS Mod 1.0.0]
   [Info   :My SMS Mod] My SMS Mod v1.0.0 loaded!
   ```

### File Structure in BepInEx
If your mod has additional files (textures, configs, data), create a subfolder:
```
BepInEx/
└── plugins/
    └── YourModName/
        ├── YourModName.dll
        ├── config.json       (optional)
        └── assets/           (optional)
```

---

## How the Mod Architecture Works

### BepInEx Plugin Lifecycle

BepInEx is a third-party modloader that hooks into the Unity engine at startup via a doorstop proxy DLL. It is not part of the game itself — you install it by extracting its files into the game folder.

```
Game starts
  └── BepInEx loads (via doorstop injection)
        └── Scans plugins/ for DLLs with [BepInPlugin]
              └── Calls Awake() on each plugin
                    └── Plugin subscribes to SceneManager.sceneLoaded
                          └── OnSceneLoaded() fires when scenes change
                                └── Update() runs every frame
                                      └── loadedCore flag gates one-time init
```

### The `loadedCore` Pattern

All SMS mods use a boolean flag pattern in `Update()` to run initialization code exactly once per scene load:

```csharp
public void Update()
{
    if (currentScene.name == "CoreGameScene" && !loadedCore)
    {
        // This runs ONCE when CoreGameScene is ready
        InitializeCoreScene();
        loadedCore = true;
    }
}
```

This is necessary because `OnSceneLoaded` fires before all GameObjects are fully initialized. Waiting one frame via `Update()` ensures the scene hierarchy is complete.

### Two Scenes to Know

| Scene | Purpose |
|-------|---------|
| `GameStart` | Main menu, title screen |
| `CoreGameScene` | All gameplay — overworld, dialogue, events, minigames |

---

## Key Game Concepts

### Game Hierarchy (CoreGameScene)

The full hierarchy is in `ReferenceClasses/CoreGameScene_Hierarchy_1.8E.txt`. Here are the key root-level GameObjects every mod interacts with (names are the **exact strings** for `GameObject.Find()`):

#### Core Systems
| `GameObject.Find(...)` | Variable Name | Purpose |
|------------------------|---------------|---------|
| `"9_MainCanvas"` | mainCanvas | Main UI — Starmaker profile, save/load, desktop, wallpaper |
| `"Attractor_Canvas"` | attractorCanvas | Secondary UI overlay canvas |
| `"SaveManager"` | saveLoadSystem | Save/load management |
| `"Main Camera"` | mainCamera | Primary camera with PixelPerfectCamera |
| `"EventSystem"` | — | Unity input event system |

#### Content Managers
| `GameObject.Find(...)` | Variable Name | Purpose |
|------------------------|---------------|---------|
| `"2_Bust_Manager"` | bustManager | Character bust/portrait display |
| `"4_CG_Manager-Sexy"` | cGManagerSexy | CG scene manager (primary) |
| `"4_CG_Manager-Sexy_Two"` | — | CG scene manager (secondary) |
| `"4_CG_Manager-Sexy_Three"` | — | CG scene manager (tertiary) |
| `"4_CG_Manager-Sexy_Four"` | — | CG scene manager (quaternary) |
| `"4_CG_Manager-Photos"` | — | Photo CG manager |
| `"4_CG_Manager-PrivatePhotos"` | — | Private photo CG manager |
| `"SpecialBusts"` | — | Special character bust variants |
| `"4_Bust_Effects"` | — | Bust visual effects |
| `"5_CG_EndingArt"` | — | Ending artwork manager |

#### Gameplay
| `GameObject.Find(...)` | Variable Name | Purpose |
|------------------------|---------------|---------|
| `"10_Gameplay"` | gameplay | Core gameplay systems |
| `"5_Levels"` | level | Level/location objects |
| `"8_Room_Talk"` | roomTalk | Dialogue system root |
| `"3_Dialogue_Manager"` | — | Dialogue manager |
| `"8_Core_Events"` | coreEvents | Event triggers |
| `"8_Vacation_Stories"` | — | Vacation storyline events |
| `"6_Effects"` | effects | Visual effects (transitions, particles) |
| `"12_AudioPlayer"` | audioPlayer | Audio playback system |
| `"Idle_System"` | — | Idle detection |
| `"XP_System"` | — | Experience/progression |

#### UI
| `GameObject.Find(...)` | Variable Name | Purpose |
|------------------------|---------------|---------|
| `"16_Minigames"` | — | Minigame UI container |
| `"15_EventUI"` | — | Event UI overlays |
| `"Sprite_Overlay"` | — | Sprite overlay layer |
| `"Tutorials"` | — | Tutorial system |
| `"11_PlayerData"` | — | Player data display |
| `"99_Modding"` | — | Modding support hooks |

#### Minigames (initially inactive — `GameObject.Find()` won't find them directly)
| `GameObject.Find(...)` | Purpose |
|------------------------|---------|
| `"Blackjack_Minigame"` | Blackjack tournament |
| `"Racing_Minigame"` | Racing |
| `"Barista_Game"` | Barista coffee game |
| `"Sword_Minigame"` | Sword fighting |
| `"Ghost_Minigame"` | Ghost hunting |
| `"Tabletop_Minigame"` | Tabletop board game |
| `"Camcorder_Minigame"` | Camcorder filming |
| `"Dishwashing_Minigame"` | Dishwashing |
| `"WindowCleaning_Minigame"` | Window cleaning |
| `"MilkingMinigame"` | Milking |
| `"LotteryScratch_Card"` | Lottery scratch cards |

### Game Hierarchy (GameStart)

The full hierarchy is in `ReferenceClasses/GameStart_Hierarchy_1.8E.txt`. Key objects:

| `GameObject.Find(...)` | Purpose |
|------------------------|---------|
| `"Part_One"` | Main menu container — city background, menu buttons, save slots, character creation steps |
| `"6_Effects"` | Effect canvas (white/black fade overlays) |
| `"NewIntro"` | Intro cutscene system (multi-step bars with parallax) |
| `"Transition_ComputerStart"` | Computer start transition animator |
| `"SaveManager"` | Save manager (initially inactive) |
| `"NanoSave"` | NanoSave slot loader UI (initially inactive) |

### GameCreator Framework

Starmaker Story uses the [GameCreator 2](https://www.gamecreator.io/) Unity framework extensively. Key systems:

- **Dialogue** — Tree-based dialogue with actors, expressions, choices
- **Variables** — Global/local named variables for game state
- **Quests** — Task tracking and progression
- **Visual Scripting** — Instructions, conditions, triggers
- **Signals** — Event broadcasting between GameObjects

### Reflection-Heavy Development

Because you're modding a compiled Unity game (not the source project), most interaction with game internals requires **C# reflection**. The `Debugging.cs` file includes helper methods for this:

```csharp
// Read a private field
var value = Debugging.GetPrivateField<string>(component, "m_FieldName");

// Write a private field
Debugging.SetPrivateField(component, "m_FieldName", newValue);
```

---

## Common Modding Patterns

### Finding GameObjects

```csharp
// By exact name — all SMS mods cache these in static fields during InitializeCoreScene
attractorCanvas = GameObject.Find("Attractor_Canvas")?.transform;
bustManager     = GameObject.Find("2_Bust_Manager")?.transform;
cGManagerSexy   = GameObject.Find("4_CG_Manager-Sexy")?.transform;
coreEvents      = GameObject.Find("8_Core_Events")?.transform;
effects         = GameObject.Find("6_Effects")?.transform;
gameplay        = GameObject.Find("10_Gameplay")?.transform;
level           = GameObject.Find("5_Levels")?.transform;
mainCanvas      = GameObject.Find("9_MainCanvas")?.transform;
roomTalk        = GameObject.Find("8_Room_Talk")?.transform;

// Traversing child paths with transform.Find()
var saveLoadUI = mainCanvas.Find("SaveLoadSystem");
var introMoment = mainCanvas.Find("Starmaker/Intro_Moment");

// Finding inactive objects (GameObject.Find only works on active objects)
public static Transform FindInactiveObject(Transform parent, string name)
{
    foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
    {
        if (child.name == name) return child;
    }
    return null;
}
```

### Using Reflection

```csharp
using System.Reflection;

// Get a private/internal field from a component
var field = component.GetType().GetField("m_PrivateField",
    BindingFlags.NonPublic | BindingFlags.Instance);
var value = field?.GetValue(component);

// Call a private method
var method = component.GetType().GetMethod("PrivateMethod",
    BindingFlags.NonPublic | BindingFlags.Instance);
method?.Invoke(component, new object[] { arg1, arg2 });
```

### Harmony Patching

[Harmony](https://harmony.pardeike.net/) lets you intercept and modify game methods at runtime:

```csharp
using HarmonyLib;

// In your Awake() method:
var harmony = new Harmony(pluginGuid);
harmony.PatchAll();

// Patch class (can be in a separate file):
[HarmonyPatch(typeof(SomeGameClass), "SomeMethod")]
class MyPatch
{
    // Runs BEFORE the original method
    static void Prefix(SomeGameClass __instance)
    {
        // Modify inputs, skip original, etc.
    }

    // Runs AFTER the original method
    static void Postfix(SomeGameClass __instance, ref ReturnType __result)
    {
        // Modify outputs, add behavior, etc.
    }
}
```

### Loading Custom Assets

#### Embedded Resources (textures, audio packed into the DLL)
```csharp
// Add files as EmbeddedResource in .csproj:
// <EmbeddedResource Include="Textures\MySprite.png" />

using System.Reflection;

var assembly = Assembly.GetExecutingAssembly();
using (var stream = assembly.GetManifestResourceStream("SMSModTemplate.Textures.MySprite.png"))
{
    byte[] data = new byte[stream.Length];
    stream.Read(data, 0, data.Length);

    var tex = new Texture2D(2, 2);
    tex.LoadImage(data);

    var sprite = Sprite.Create(tex,
        new Rect(0, 0, tex.width, tex.height),
        new Vector2(0.5f, 0.5f));
}
```

#### External Files (loaded from disk)
```csharp
var pluginPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
var texturePath = Path.Combine(pluginPath, "assets", "MySprite.png");

if (File.Exists(texturePath))
{
    byte[] data = File.ReadAllBytes(texturePath);
    var tex = new Texture2D(2, 2);
    tex.LoadImage(data);
}
```

### Working with GameCreator

#### Reading Global Variables
```csharp
using GameCreator.Runtime.Variables;

// Find the GlobalNameVariables manager
var globalVars = GameObject.FindObjectOfType<GlobalNameVariables>();

// Use reflection to read variable values (they're stored internally)
// See ReferenceClasses/ for the internal structure
```

#### Listening to Dialogue Events
```csharp
using GameCreator.Runtime.Dialogue;

// Subscribe to dialogue events
Dialogue.EventStartLine += OnDialogueStart;
Dialogue.EventFinishLine += OnDialogueFinish;

private void OnDialogueStart(Dialogue dialogue)
{
    Logger.LogInfo($"Dialogue started on: {dialogue.gameObject.name}");
}
```

---

## Using AI for Development

This template is designed to work well with AI coding assistants (GitHub Copilot, Claude, ChatGPT, Cursor, etc.).

### Why Reference Classes Matter for AI

The `ReferenceClasses/` folder contains decompiled game code that gives AI assistants crucial context about:
- Internal field names (e.g., `m_NodeType`, `m_Text`, `m_Conditions`)
- Method signatures and return types
- Class hierarchies and inheritance chains
- Serialization patterns (`[SerializeField]`, `[SerializeReference]`)

### Tips for AI-Assisted Development

1. **Include reference classes in context** — When asking an AI for help, make sure the relevant reference files are visible (open in the editor or mentioned in your prompt).

2. **Describe what you want to modify** — Instead of "how do I change dialogues," say "I want to intercept the `Node.Run()` method to change the text before it displays."

3. **Ask for reflection code** — AI assistants can generate reflection patterns based on the reference classes:
   > "Using the Node.cs reference class, write reflection code to read the m_Text field from a Node object"

4. **Harmony patch generation** — AI assistants can write Harmony patches when given the target method signature:
   > "Write a Harmony postfix patch for Dialogue.Play() that logs when dialogue starts"

5. **Let AI explore the hierarchy** — Use the debug tools (F9 to dump hierarchy) and share the output with your AI assistant to help it understand the game structure.

### Adding More Reference Classes

When you encounter a game class you need to understand:
1. In Visual Studio, write a `using` statement or type reference for the class you're interested in (e.g., `Dialogue`, `Story`, `Node`)
2. **Right-click** the class name → **Go to Definition** (or press **F12**)
3. Visual Studio will decompile the class from the referenced DLL and show it in a read-only tab
4. **Select All** (Ctrl+A) and copy the decompiled source
5. Save it to `ReferenceClasses/YourClass.cs`
6. Add a `<None Include="ReferenceClasses\YourClass.cs" />` entry in the `.csproj`
7. The AI now has context about that class

> **Tip:** This works because the game DLLs are already referenced in the project. Visual Studio's built-in decompiler handles the rest — no external tools needed. For deeper exploration (browsing entire assemblies, searching across namespaces), [dnSpy](https://github.com/dnSpy/dnSpy) or [ILSpy](https://github.com/icsharpcode/ILSpy) are still useful.

---

## Customizing the Template

### Changing the .NET Version
If you need .NET 4.8 features (some SMS mods use this):
```xml
<!-- In .csproj -->
<TargetFrameworkVersion>v4.8</TargetFrameworkVersion>
```

### Adding New DLL References
If you need to use classes from a game DLL that isn't already referenced in the `.csproj`:

1. Copy the DLL into `Libraries/` (if not already there)
2. Add a `<Reference>` entry in the `.csproj`:
```xml
<Reference Include="GameCreator.Runtime.Inventory">
  <HintPath>..\Libraries\GameCreator.Runtime.Inventory.dll</HintPath>
  <Private>False</Private>
</Reference>
```
3. Rebuild the project

> **Tip:** In Visual Studio you can also right-click **References** → **Add Reference** → **Browse** → navigate to `Libraries/` and select the DLL. This adds the entry to the `.csproj` automatically.

### Adding NuGet Packages
If you need additional packages (e.g., Newtonsoft.Json):

1. Right-click the project in VS → Manage NuGet Packages
2. Install the package
3. A `packages.config` file will be created automatically

Common packages used by existing mods:
- `Newtonsoft.Json` (13.0.4) — JSON parsing for config files and data
- `System.Memory` (4.6.3) — Span/Memory support for .NET Framework

### Adding Embedded Resources
To bundle files (textures, audio, data) inside your DLL:

```xml
<!-- In .csproj, add to an ItemGroup -->
<EmbeddedResource Include="Textures\MyImage.png" />
<EmbeddedResource Include="Audio\MySound.ogg" />
<EmbeddedResource Include="Data\config.json" />
```

### Removing Debug Module
For release builds, you can exclude `Debugging.cs`:
1. Remove the `<Compile Include="Debugging.cs" />` line from `.csproj`
2. Or simply delete `Debugging.cs` from the project

---

## Creating Art Assets

If your mod adds new characters, scenes, or CGs, you'll need art that matches Starmaker Story's distinctive pixel-art style. This section describes a full pipeline for generating game-consistent art using AI image generation, with manual touch-up at the end.

> **Note:** This is one proven workflow — not the only way. Adapt it to your own tools and preferences.

### Overview of the Workflow

```
1. Train a LoRA on the game's art style (Kohya's GUI)
2. Generate bust/scene images with Stable Diffusion (Forge Neo + Illustrious-based model + LoRA)
3. Remove the white background (rembg extension)
4. Compose: paste the character onto a level background + add outlines
5. Pixelize the composed image (Pixelization extension)
6. Final touch-up in an image editor (Paint.NET, Photoshop, etc.)
```

### Step 1 — Train a LoRA on the Game's Art Style

A **LoRA** (Low-Rank Adaptation) is a small model file that teaches Stable Diffusion to reproduce a specific visual style when used alongside a base model. You train one by feeding it example images of the game's art.

**Tool:** [Kohya's GUI](https://github.com/bmaltais/kohya_ss) — a Gradio-based GUI for [Kohya's sd-scripts](https://github.com/kohya-ss/sd-scripts) (the underlying training library). It supports LoRA, DreamBooth, fine-tuning, and other training methods for SD 1.x/2.x, SDXL, SD3, FLUX, and more.

**Setup:**
1. Install Kohya's GUI following the [installation instructions](https://github.com/bmaltais/kohya_ss#local-installation-overview) (supports both `uv` and `pip` methods on Windows, Linux, and macOS)
2. Prepare a dataset of Starmaker Story art (screenshots, extracted sprites, CGs)
3. Tag/caption each image (Kohya's GUI includes WD14 tagger support)
4. Train a LoRA using the GUI — select SDXL as the base architecture if using an Illustrious-based model
5. The output is a `.safetensors` file you'll load alongside your base model in Step 2

> **Tip:** Kohya's GUI can also generate sample images during training so you can monitor quality at each checkpoint.

### Step 2 — Generate Images with Stable Diffusion

With your trained LoRA, generate character busts, scene art, or CGs using Stable Diffusion.

**Tool:** [Stable Diffusion WebUI Forge Neo](https://github.com/Haoming02/sd-webui-forge-classic/tree/neo) — a maintained fork of [lllyasviel's Stable Diffusion WebUI Forge](https://github.com/lllyasviel/stable-diffusion-webui-forge), which is itself built on top of [AUTOMATIC1111's Stable Diffusion WebUI](https://github.com/AUTOMATIC1111/stable-diffusion-webui). Forge Neo continues development with new model support, optimizations, and usability improvements. Most AUTOMATIC1111 extensions and features still work.

**Setup:**
1. Install Forge Neo by cloning the `neo` branch:
   ```bash
   git clone https://github.com/Haoming02/sd-webui-forge-classic sd-webui-forge-neo --branch neo
   ```
2. Launch via `webui-user.bat` (Windows) or `webui.sh` (Linux/macOS) — it auto-installs dependencies on first run
3. Download an **Illustrious-based model** (an SDXL-based checkpoint oriented toward anime/illustration art) and place it in `models/Stable-diffusion/`
4. Place your trained LoRA `.safetensors` file in `models/Lora/`

**Generating art:**
- Load your Illustrious-based model as the checkpoint, then enable your LoRA in the generation settings
- For **bust/character art**: generate with a **white background** (e.g., include "white background" in your prompt) — the white background will be removed in the next step
- For **level backgrounds**: generate separately without characters
- For **scene/CG art**: you may generate the full scene directly if the LoRA captures enough context

### Step 3 — Remove the Background

Character bust art needs a transparent background so it can be layered over level backgrounds in the game.

**Tool:** [stable-diffusion-webui-rembg](https://github.com/AUTOMATIC1111/stable-diffusion-webui-rembg) — a WebUI extension that wraps the [rembg](https://github.com/danielgatis/rembg) library. It provides a UI in the **Extras** tab for removing image backgrounds using neural network models (u2net, ISNet, BiRefNet, and others). Models are downloaded automatically on first use.

**Setup & compatibility:**
- This extension was originally written for AUTOMATIC1111's WebUI. To use it with **Forge Neo**, you may need to make manual code edits to the extension's scripts for compatibility. An AI coding assistant can help identify and apply the necessary changes.
- Install by cloning the repo into Forge Neo's `extensions/` folder, then restart the WebUI.

**Usage:**
1. Go to the **Extras** tab in the WebUI
2. Upload your generated character image (with white background)
3. Select a background removal model — `u2net` works for general use; `isnet-anime` is optimized for anime-style characters
4. Process the image to get a transparent-background PNG

### Step 4 — Compose the Scene

With the transparent-background character art and a level background, combine them into a final scene.

**Tools:** Any image editor that supports layers and transparency. [Paint.NET](https://www.getpaint.net/) (free, Windows) is a good option.

**Process:**
1. Open the level background (either an already-generated background for the game, or a new one generated in Step 2)
2. Paste the transparent character art on top and position it
3. Optionally **add outlines** around the character to match the game's art style — Paint.NET plugins or the built-in outline/stroke effects can help with this
4. Flatten and export for the next step

### Step 5 — Pixelize the Image

Starmaker Story uses pixel art. This step converts your high-resolution composed image into pixel art.

**Tool:** [stable-diffusion-webui-pixelization](https://github.com/AUTOMATIC1111/stable-diffusion-webui-pixelization) — a WebUI extension that wraps the [Pixelization](https://github.com/WuZongWei6/Pixelization) method from the SIGGRAPH Asia 2022 paper "Make Your Own Sprites: Aliasing-Aware and Cell-Controllable Pixelization." It converts images into pixel art using a neural network pipeline. The UI appears in the **Extras** tab.

**Setup & compatibility:**
- This extension was also originally written for AUTOMATIC1111's WebUI. Like rembg, it may need **manual code edits** to work with Forge Neo — an AI coding assistant can help.
- Clone the repo into Forge Neo's `extensions/` folder.
- Download the three required model checkpoint files and place them in the extension's `checkpoints/` directory:
  - `pixelart_vgg19.pth` — Structure extractor (VGG-19 pretrained on pixel art)
  - `alias_net.pth` — Aliasing-aware encoder-decoder network
  - `160_net_G_A.pth` — Image-to-pixel-art generator network (I2PNet)
  - Download links are on the [extension's README](https://github.com/AUTOMATIC1111/stable-diffusion-webui-pixelization#installation)

**Usage:**
1. Go to the **Extras** tab in the WebUI
2. Upload your composed scene image
3. Run pixelization — experiment with settings for the best result

**Common post-pixelization fixes:**
- **Lineart borders:** Pixels near lineart edges may have artifacts or color bleeding — clean these up manually
- **Sharpness:** The output may need sharpness adjustments to match the game's crispness

> **License note:** The original Pixelization models are licensed for **non-commercial scientific research purposes only**. Review the [license](https://github.com/WuZongWei6/Pixelization/blob/main/LICENSE.md) before use.

### Step 6 — Final Touch-Up

The pixelized output will likely need manual corrections to match the game's art quality.

**Tool:** [Paint.NET](https://www.getpaint.net/) (or any pixel-level image editor like Aseprite, Photoshop, GIMP, etc.)

**Common touch-ups:**
- Fix stray pixels or color inconsistencies introduced by the pixelization
- Adjust palette to match the game's existing color scheme
- Clean up edges where the character meets the background
- Ensure the final resolution and pixel density match the game's existing assets

### Art Pipeline Tools Summary

| Step | Tool | Purpose | Link |
|------|------|---------|------|
| LoRA Training | Kohya's GUI | Train a style LoRA on the game's art | [GitHub](https://github.com/bmaltais/kohya_ss) |
| Image Generation | SD WebUI Forge Neo | Generate images with SD + LoRA | [GitHub (neo branch)](https://github.com/Haoming02/sd-webui-forge-classic/tree/neo) |
| Background Removal | webui-rembg | Remove white backgrounds | [GitHub](https://github.com/AUTOMATIC1111/stable-diffusion-webui-rembg) |
| Pixelization | webui-pixelization | Convert to pixel art | [GitHub](https://github.com/AUTOMATIC1111/stable-diffusion-webui-pixelization) |
| Scene Composition & Touch-Up | Paint.NET (or similar) | Layer compositing, outlines, final fixes | [getpaint.net](https://www.getpaint.net/) |

> **A1111 extension compatibility:** Both the rembg and pixelization extensions were built for [AUTOMATIC1111's Stable Diffusion WebUI](https://github.com/AUTOMATIC1111/stable-diffusion-webui). They generally work with Forge Neo (which is built on the same codebase), but may require minor code adjustments. If you encounter errors, an AI coding assistant can typically identify and fix the incompatible parts.

---

## Troubleshooting

### Build Errors

| Error | Cause | Fix |
|-------|-------|-----|
| `Could not resolve reference "BepInEx"` | DLL missing from Libraries/ | Copy `BepInEx.dll` from `BepInEx\core\` into `Libraries/` |
| `The type or namespace 'BepInEx' could not be found` | DLL present but no `<Reference>` in .csproj | Verify the `<HintPath>` in .csproj points to `Libraries/` |
| `Could not resolve reference "UnityEngine.XYZModule"` | Missing a Unity module DLL | Copy the specific DLL from the game's `Managed/` folder |
| `The type or namespace 'X' could not be found` | Using a namespace from a DLL not referenced in .csproj | Add a `<Reference>` entry for that DLL in the `.csproj` (see [Setting Up Libraries](#setting-up-libraries)) |
| `Target framework not installed` | Missing .NET 4.7.2 targeting pack | Install via VS Installer → Individual Components |

### Runtime Issues

| Issue | Cause | Fix |
|-------|-------|-----|
| Mod not loading | DLL not in plugins/ folder | Verify path: `BepInEx\plugins\YourMod.dll` |
| Mod loads but nothing happens | Wrong scene name in Update() | Check `LogOutput.log` for scene names |
| NullReferenceException in Update() | GameObject not found | Add null checks; object may not exist yet |
| Harmony patch not firing | Wrong method signature | Double-check parameter types with dnSpy |
| `FileNotFoundException` | Missing dependency DLL | Ensure all referenced NuGet packages are deployed |

### Checking Logs
BepInEx logs are at:
```
<Starmaker Story>\BepInEx\LogOutput.log
```

For real-time log viewing, enable the BepInEx console in `BepInEx\config\BepInEx.cfg`:
```ini
[Logging.Console]
Enabled = true
```

---

## Existing SMS Mods (Examples)

These open-source mods follow the same architecture as this template:

| Mod | Description | Complexity |
|-----|-------------|-----------|
| **SMSDiagDebug** | Development diagnostics — scene logging, variable monitoring, hierarchy inspection | Low (3 files) |
| **SMSGallery** | CG/scene gallery viewer with multi-save unlocking | Medium (12 files) |
| **SMSJosefStory** | Character replacement mod with custom textures and dialogue patches | Medium (2 files + assets) |
| **SMSAndroids** | Full content mod — new characters, quests, minigames, physics systems | High (25+ files) |

Studying these mods (especially SMSDiagDebug for simplicity) is the best way to learn the patterns.

---

## Resources

- **BepInEx 5.4.23.3 Download**: https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3
- **BepInEx Documentation**: https://docs.bepinex.dev/
- **BepInEx Install Guide**: https://docs.bepinex.dev/articles/user_guide/installation/index.html
- **Harmony Wiki**: https://harmony.pardeike.net/
- **dnSpy (Decompiler)**: https://github.com/dnSpy/dnSpy
- **ILSpy (Decompiler)**: https://github.com/icsharpcode/ILSpy
- **GameCreator 2 Docs**: https://docs.gamecreator.io/gamecreator/
- **Unity Scripting Reference**: https://docs.unity3d.com/ScriptReference/

---

*This template was created to help the Starmaker Story modding community get started quickly. Happy modding!*
