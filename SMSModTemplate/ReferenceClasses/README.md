# Reference Classes

This folder contains **decompiled source code** from Starmaker Story and its GameCreator framework. These files are included as **reference only** — they are **not compiled** into your mod DLL.

## Purpose

When developing BepInEx mods for Starmaker Story, you often need to interact with internal game classes through reflection. These reference files help you (and AI coding assistants) understand:

- **Field names** — e.g., `m_NodeType`, `m_Text`, `m_Conditions`
- **Method signatures** — e.g., `Node.Run(int id, Story story, Args args)`
- **Class hierarchies** — e.g., `NodeTypeText : TNodeType`
- **Serialization structure** — which fields are `[SerializeField]` vs `[NonSerialized]`

## How These Were Obtained

These classes were decompiled from the game's managed DLLs using tools like:
- [dnSpy](https://github.com/dnSpy/dnSpy) (recommended)
- [ILSpy](https://github.com/icsharpcode/ILSpy)
- [dotPeek](https://www.jetbrains.com/decompiler/)

The primary DLLs to decompile are:
- `Assembly-CSharp.dll` — The game's own code
- `GameCreator.Runtime.Core.dll` — GameCreator core framework
- `GameCreator.Runtime.Dialogue.dll` — Dialogue system
- `GameCreator.Runtime.Quests.dll` — Quest system
- Note: `GameCreator.Runtime.Variables` and `GameCreator.Runtime.VisualScripting` namespaces are bundled inside `GameCreator.Runtime.Core.dll` — there are no separate DLLs for them

## How to Add More Reference Classes

1. Open the DLL you want to inspect in dnSpy or ILSpy
2. Navigate to the class you need
3. Copy the decompiled source and save it as a `.cs` file here
4. The `.csproj` already excludes this folder from compilation (files are listed as `<None>` items)

## Using with AI Assistants

These reference files are especially valuable when working with AI coding tools (GitHub Copilot, Claude, ChatGPT, etc.). When you include these files in your project, AI assistants can:

- Suggest correct field names for reflection calls
- Understand the game's event system and callback patterns
- Help write Harmony patches with accurate method signatures
- Generate code that matches the game's internal patterns

**Tip:** When asking an AI for help, mention that the `ReferenceClasses/` folder contains decompiled game code for context.

## Included Files

### Scene Hierarchy Dumps

These files list **every GameObject, Component, and child** in the game's two scenes. They are invaluable for finding the correct paths for `GameObject.Find()` and `transform.Find()` calls.

| File | Scene | Contents |
|------|-------|----------|
| `CoreGameScene_Hierarchy_1.8E.txt` | `CoreGameScene` | Full gameplay scene — all managers, UI, levels, minigames, dialogues |
| `GameStart_Hierarchy_1.8E.txt` | `GameStart` | Main menu — intro cutscenes, save slots, settings, character creation |

Each entry shows the GameObject name, active state (`self:True/False` and `hierarchy:True/False`), and all attached Components.

### Decompiled GameCreator Classes

| File | Namespace | Description |
|------|-----------|-------------|
| `Args.cs` | `GameCreator.Runtime.Common` | Argument passing between GameCreator systems (Self/Target pattern) |
| `Content.cs` | `GameCreator.Runtime.Dialogue` | Dialogue tree content — roles, skins, time mode, tag lookup |
| `Dialogue.cs` | `GameCreator.Runtime.Dialogue` | Main Dialogue MonoBehaviour — `Play()`, `Stop()`, event hooks |
| `DialogueUI.cs` | `GameCreator.Runtime.Dialogue.UnityUI` | UI rendering for dialogues — speech skins, animations, open/close |
| `Node.cs` | `GameCreator.Runtime.Dialogue` | Individual dialogue node — text, audio, animation, branching logic |
| `NodeTypeChoice.cs` | `GameCreator.Runtime.Dialogue` | Choice node — player picks from options with timed/shuffle support |
| `NodeTypeRandom.cs` | `GameCreator.Runtime.Dialogue` | Random node — picks random child with optional repeat prevention |
| `NodeTypeText.cs` | `GameCreator.Runtime.Dialogue` | Text node — simple dialogue line display |
| `Story.cs` | `GameCreator.Runtime.Dialogue` | Story controller — plays through node tree with jump/exit support |
| `Visits.cs` | `GameCreator.Runtime.Dialogue` | Tracks visited nodes and tags for conditional branching |

## Important Notes

- **Do not compile these files** — they reference internal types that aren't available at build time
- **These are approximations** — decompiled code may differ slightly from the original source
- **Game updates may change these** — re-decompile after major Starmaker Story updates
- **Use reflection in your mod code** — don't try to directly instantiate these classes
