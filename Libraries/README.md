# Libraries

This folder should contain the game's managed DLL files and BepInEx framework DLLs that your mod references at compile time.

**These DLLs are NOT included in this repository** because they are proprietary files from the game and its dependencies. You must extract them yourself from your own copy of Starmaker Story.

> **Important:** [BepInEx](https://github.com/BepInEx/BepInEx) is a third-party modloader — it does not ship with the game. You must download and install [BepInEx v5.4.23.3](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3) into your game folder **before** you can copy its DLLs here or load any mods. Later versions (5.4.23.4+) have been reported to cause issues with Starmaker Story.

## How This Works

The `.csproj` file contains `<Reference>` entries with `<HintPath>` pointing to this `Libraries/` folder for every DLL the template needs. When you copy the DLLs here, Visual Studio (or MSBuild) resolves them automatically.

> **Note:** Simply placing a DLL in this folder does **not** automatically make it a compile reference. Only DLLs that have a matching `<Reference>` entry in the `.csproj` are used. If you need to reference additional game DLLs (e.g., `GameCreator.Runtime.Inventory.dll`), you must also add a `<Reference>` entry in the `.csproj`.

## Required DLLs

**All** of the following DLLs are referenced in the `.csproj` and must be present for the template to compile. The easiest approach is to copy everything (see [Quick Setup](#quick-setup-script)), but if you prefer a minimal setup, here is the complete list:

### BepInEx Framework
Copy from `<Starmaker Story>\BepInEx\core\` (after installing BepInEx):
```
BepInEx.dll
0Harmony.dll
```

### Game & GameCreator
Copy from `<Starmaker Story>\Starmaker Story_Data\Managed\`:
```
Assembly-CSharp.dll
GameCreator.Runtime.Core.dll        (also contains Variables and VisualScripting namespaces)
GameCreator.Runtime.Dialogue.dll
GameCreator.Runtime.Quests.dll
```

### Unity Core
```
UnityEngine.dll
UnityEngine.CoreModule.dll
UnityEngine.UI.dll
UnityEngine.UIModule.dll
UnityEngine.IMGUIModule.dll
```

### Unity Modules (all referenced in .csproj)
```
Unity.InputSystem.dll
Unity.InputSystem.ForUI.dll
Unity.TextMeshPro.dll
UnityEngine.AssetBundleModule.dll
UnityEngine.AudioModule.dll
UnityEngine.ContentLoadModule.dll
UnityEngine.ImageConversionModule.dll
UnityEngine.InputForUIModule.dll
UnityEngine.InputLegacyModule.dll
UnityEngine.InputModule.dll
UnityEngine.JSONSerializeModule.dll
UnityEngine.ParticleSystemModule.dll
UnityEngine.Physics2DModule.dll
UnityEngine.PhysicsModule.dll
UnityEngine.PropertiesModule.dll
UnityEngine.RuntimeInitializeOnLoadManagerInitializerModule.dll
UnityEngine.SpriteMaskModule.dll
UnityEngine.SpriteShapeModule.dll
UnityEngine.TextCoreFontEngineModule.dll
UnityEngine.TextCoreTextEngineModule.dll
UnityEngine.TextRenderingModule.dll
UnityEngine.TilemapModule.dll
UnityEngine.UIElementsModule.dll
UnityEngine.VFXModule.dll
```

## Where to Find the Game Files

### Windows
The game's managed DLLs are located at:
```
<Game Install Folder>\Starmaker Story_Data\Managed\
```

BepInEx core DLLs (after BepInEx is installed into the game folder):
```
<Game Install Folder>\BepInEx\core\
```

### macOS
```
<Game Install Folder>/Contents/Resources/Data/Managed/
<Game Install Folder>/BepInEx/core/
```

## Quick Setup Script

On Windows, run this from the project root (adjust the game path). This copies everything and is the recommended approach:

```powershell
$gamePath = "C:\Games\Starmaker Story"
$managedPath = "$gamePath\Starmaker Story_Data\Managed"
$bepinexPath = "$gamePath\BepInEx\core"

# Copy all managed DLLs (covers all Unity, GameCreator, and game assemblies)
Copy-Item "$managedPath\*.dll" ".\Libraries\" -Force

# Copy BepInEx core (these are in a separate folder)
Copy-Item "$bepinexPath\BepInEx.dll" ".\Libraries\" -Force
Copy-Item "$bepinexPath\0Harmony.dll" ".\Libraries\" -Force

Write-Host "Done! Copied DLLs to Libraries/"
```
