using BepInEx;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SMSModTemplate
{
    [BepInPlugin(pluginGuid, pluginName, pluginVersion)]
    public class Core : BaseUnityPlugin
    {
        #region Plugin Info
        // IMPORTANT: Change these values for your mod!
        // The GUID must be unique across all BepInEx plugins. Use the format:
        //   yourname.starmakerstory.yourmodname.core
        public const string pluginGuid = "yourname.starmakerstory.smsmodtemplate.core";
        public const string pluginName = "My SMS Mod";
        public const string pluginVersion = "1.0.0";
        #endregion

        #region Global State
        /// <summary>Whether the CoreGameScene has been initialized this scene load.</summary>
        public static bool loadedCore = false;

        /// <summary>The currently active Unity scene.</summary>
        public static Scene currentScene;

        /// <summary>Path to the game's root directory (parent of the Data folder).</summary>
        public static string exePath;

        // ---------------------------------------------------------------
        // Common root-object references used by SMS mods.
        // These names come from the CoreGameScene hierarchy (v1.8E).
        // See ReferenceClasses/CoreGameScene_Hierarchy_1.8E.txt for the
        // full scene tree.
        //
        // Uncomment the ones your mod needs:
        //
        //   public static Transform attractorCanvas;  // "Attractor_Canvas"
        //   public static Transform bustManager;       // "2_Bust_Manager"
        //   public static Transform cGManagerSexy;     // "4_CG_Manager-Sexy"
        //   public static Transform coreEvents;        // "8_Core_Events"
        //   public static Transform effects;           // "6_Effects"
        //   public static Transform gameplay;          // "10_Gameplay"
        //   public static Transform level;             // "5_Levels"
        //   public static Transform mainCanvas;        // "9_MainCanvas"
        //   public static Transform roomTalk;          // "8_Room_Talk"
        //   public static Transform audioPlayer;       // "12_AudioPlayer"
        //   public static Transform mainCamera;        // "Main Camera"
        // ---------------------------------------------------------------
        #endregion

        /// <summary>
        /// Called once when BepInEx loads this plugin. Subscribe to events here.
        /// </summary>
        public void Awake()
        {
            // Resolve the game's root path (works on both Windows and macOS)
            exePath = Application.dataPath;
            if (Application.platform == RuntimePlatform.OSXPlayer)
            {
                exePath += "/../../";
            }
            else if (Application.platform == RuntimePlatform.WindowsPlayer)
            {
                exePath += "/../";
            }

            // Listen for scene changes — this is the primary entry point for mod logic
            SceneManager.sceneLoaded += OnSceneLoaded;

            Logger.LogInfo($"{pluginName} v{pluginVersion} loaded!");
        }

        /// <summary>
        /// Called every time a Unity scene finishes loading.
        /// Use this to detect when the game enters specific scenes, or reloads.
        /// </summary>
        public void OnSceneLoaded(Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            currentScene = scene;
            loadedCore = false;

            Logger.LogInfo($"Scene loaded: {scene.name} (build index {scene.buildIndex})");
        }

        /// <summary>
        /// Called every frame. Use the loadedCore flag pattern to run
        /// one-time initialization after a scene is fully ready.
        /// </summary>
        public void Update()
        {
            // The game's main gameplay scene is called "CoreGameScene".
            // The main menu / title scene is called "GameStart".
            if (currentScene.name == "CoreGameScene")
            {
                if (!loadedCore)
                {
                    InitializeCoreScene();
                    loadedCore = true;
                }

                // Per-frame logic for CoreGameScene goes here.
                // Example: check for key presses, update UI, etc.
            }
        }

        /// <summary>
        /// One-time initialization when CoreGameScene loads.
        /// Find GameObjects, set up UI, apply patches, etc.
        /// </summary>
        private void InitializeCoreScene()
        {
            Logger.LogInfo("CoreGameScene initialized — setting up mod...");

            // ---------------------------------------------------------------
            // ROOT GAMEOBJECTS — CoreGameScene (v1.8E)
            // These are the exact names used by all existing SMS mods.
            // Full hierarchy: ReferenceClasses/CoreGameScene_Hierarchy_1.8E.txt
            //
            // --- Core Systems ---
            //   GameObject.Find("9_MainCanvas")             → Main UI (Starmaker profile, save/load, desktop)
            //   GameObject.Find("Attractor_Canvas")         → Secondary UI overlay canvas
            //   GameObject.Find("SaveManager")              → Save/load system
            //   GameObject.Find("Main Camera")              → Main camera with PixelPerfectCamera
            //   GameObject.Find("EventSystem")              → Unity input event system
            //
            // --- Content Managers ---
            //   GameObject.Find("2_Bust_Manager")           → Character bust/portrait display
            //   GameObject.Find("4_CG_Manager-Sexy")        → CG scene manager (primary)
            //   GameObject.Find("4_CG_Manager-Sexy_Two")    → CG scene manager (secondary)
            //   GameObject.Find("4_CG_Manager-Sexy_Three")  → CG scene manager (tertiary)
            //   GameObject.Find("4_CG_Manager-Sexy_Four")   → CG scene manager (quaternary)
            //   GameObject.Find("4_CG_Manager-Photos")      → Photo CG manager
            //   GameObject.Find("4_CG_Manager-PrivatePhotos")→ Private photo CG manager
            //   GameObject.Find("SpecialBusts")             → Special character bust variants
            //   GameObject.Find("4_Bust_Effects")           → Bust visual effects
            //   GameObject.Find("5_CG_EndingArt")           → Ending artwork manager
            //
            // --- Gameplay ---
            //   GameObject.Find("10_Gameplay")              → Core gameplay systems
            //   GameObject.Find("5_Levels")                 → Level/location objects
            //   GameObject.Find("8_Room_Talk")               → Dialogue system root
            //   GameObject.Find("3_Dialogue_Manager")       → Dialogue manager
            //   GameObject.Find("8_Core_Events")            → Event triggers
            //   GameObject.Find("8_Vacation_Stories")        → Vacation storyline events
            //   GameObject.Find("6_Effects")                → Visual effects (transitions, particles)
            //   GameObject.Find("12_AudioPlayer")           → Audio playback system
            //   GameObject.Find("Idle_System")              → Idle detection
            //   GameObject.Find("XP_System")                → Experience/progression system
            //
            // --- UI ---
            //   GameObject.Find("16_Minigames")             → Minigame UI container
            //   GameObject.Find("15_EventUI")               → Event UI overlays
            //   GameObject.Find("Sprite_Overlay")           → Sprite overlay layer
            //   GameObject.Find("Tutorials")                → Tutorial system
            //   GameObject.Find("11_PlayerData")            → Player data display
            //   GameObject.Find("99_Modding")               → Modding support hooks
            //
            // --- Minigames (initially inactive) ---
            //   GameObject.Find("Blackjack_Minigame")       → [inactive] Blackjack
            //   GameObject.Find("Racing_Minigame")          → [inactive] Racing
            //   GameObject.Find("Barista_Game")             → [inactive] Barista
            //   GameObject.Find("Sword_Minigame")           → [inactive] Sword fighting
            //   GameObject.Find("Ghost_Minigame")           → [inactive] Ghost hunting
            //   GameObject.Find("Tabletop_Minigame")        → [inactive] Tabletop game
            //   GameObject.Find("Camcorder_Minigame")       → [inactive] Camcorder
            //   GameObject.Find("Dishwashing_Minigame")     → [inactive] Dishwashing
            //   GameObject.Find("WindowCleaning_Minigame")  → [inactive] Window cleaning
            //   GameObject.Find("MilkingMinigame")          → [inactive] Milking
            //
            // Example usage (every SMS mod does this):
            //   attractorCanvas = GameObject.Find("Attractor_Canvas")?.transform;
            //   bustManager     = GameObject.Find("2_Bust_Manager")?.transform;
            //   cGManagerSexy   = GameObject.Find("4_CG_Manager-Sexy")?.transform;
            //   coreEvents      = GameObject.Find("8_Core_Events")?.transform;
            //   effects         = GameObject.Find("6_Effects")?.transform;
            //   gameplay        = GameObject.Find("10_Gameplay")?.transform;
            //   level           = GameObject.Find("5_Levels")?.transform;
            //   mainCanvas      = GameObject.Find("9_MainCanvas")?.transform;
            //   roomTalk        = GameObject.Find("8_Room_Talk")?.transform;
            // ---------------------------------------------------------------

            Logger.LogInfo("Mod initialization complete!");
        }
    }
}
