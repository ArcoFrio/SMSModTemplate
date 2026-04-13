using BepInEx;
using GameCreator.Runtime.Common;
using GameCreator.Runtime.Dialogue;
using GameCreator.Runtime.Variables;
using GameCreator.Runtime.VisualScripting;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SMSModTemplate
{
    /// <summary>
    /// Optional debug companion plugin. Logs scene changes, helps inspect
    /// the game hierarchy, and provides utilities for development.
    /// 
    /// You can keep this file during development and remove it (and its
    /// Compile entry in the .csproj) before distributing your mod.
    /// </summary>
    [BepInPlugin(pluginGuid, Core.pluginName + " - Debug", Core.pluginVersion)]
    internal class Debugging : BaseUnityPlugin
    {
        #region Plugin Info
        public const string pluginGuid = "yourname.starmakerstory.smsmodtemplate.debug";
        #endregion

        // Scene change tracking
        private string lastSceneName = "";

        // Global variable monitoring
        private Dictionary<IdString, GlobalVariableChangeTracker> variableTrackers = new Dictionary<IdString, GlobalVariableChangeTracker>();
        private float monitoringInterval = 0.1f; // Check every 0.1 seconds
        public bool isMonitoring = false;
        private Coroutine monitoringCoroutine;

        public void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            Logger.LogInfo("Debug module initialized — scene monitoring active");
        }

        public void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        #region Scene Monitoring

        private void OnSceneLoaded(Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            Logger.LogInfo($"[DEBUG] Scene LOADED: \"{scene.name}\" (index {scene.buildIndex}, mode {mode})");
            Logger.LogInfo($"[DEBUG]   Previous scene: \"{lastSceneName}\"");
            lastSceneName = scene.name;

            // Log root GameObjects in the scene
            LogSceneHierarchy(scene);
        }

        private void OnSceneUnloaded(Scene scene)
        {
            Logger.LogInfo($"[DEBUG] Scene UNLOADED: \"{scene.name}\"");
        }

        /// <summary>
        /// Logs all root-level GameObjects in a scene. Useful for discovering
        /// the game's hierarchy structure.
        /// </summary>
        private void LogSceneHierarchy(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            Logger.LogInfo($"[DEBUG] Root GameObjects in \"{scene.name}\" ({roots.Length} total):");
            foreach (var go in roots)
            {
                Logger.LogInfo($"[DEBUG]   - {go.name} (active: {go.activeSelf}, children: {go.transform.childCount})");
            }
        }

        #endregion

        #region Hierarchy Inspection Utilities

        /// <summary>
        /// Recursively prints the full hierarchy under a Transform.
        /// Call from the BepInEx console or via a key binding.
        /// Usage: PrintHierarchy(someTransform, depth: 3);
        /// </summary>
        public void PrintHierarchy(Transform root, int depth = 2, int currentDepth = 0)
        {
            if (root == null || currentDepth > depth) return;

            string indent = new string(' ', currentDepth * 2);
            Logger.LogInfo($"[HIER] {indent}{root.name} (active: {root.gameObject.activeSelf})");

            for (int i = 0; i < root.childCount; i++)
            {
                PrintHierarchy(root.GetChild(i), depth, currentDepth + 1);
            }
        }

        /// <summary>
        /// Lists all Components on a GameObject and their types.
        /// Useful for understanding what scripts are attached to game objects.
        /// </summary>
        public void PrintComponents(GameObject go)
        {
            if (go == null) return;

            var components = go.GetComponents<Component>();
            Logger.LogInfo($"[COMP] Components on \"{go.name}\" ({components.Length} total):");
            foreach (var comp in components)
            {
                if (comp != null)
                    Logger.LogInfo($"[COMP]   - {comp.GetType().FullName}");
            }
        }

        #endregion

        #region Reflection Utilities

        /// <summary>
        /// Gets a private field value from an object using reflection.
        /// This is the primary technique for reading game state that
        /// isn't exposed via public API.
        /// 
        /// Usage:
        ///   var value = GetPrivateField&lt;string&gt;(someComponent, "m_FieldName");
        /// </summary>
        public static T GetPrivateField<T>(object obj, string fieldName)
        {
            if (obj == null) return default;

            var field = obj.GetType().GetField(fieldName,
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null)
            {
                Debug.LogWarning($"[DEBUG] Field '{fieldName}' not found on {obj.GetType().Name}");
                return default;
            }

            return (T)field.GetValue(obj);
        }

        /// <summary>
        /// Sets a private field value on an object using reflection.
        /// Use with caution — modifying internal game state can cause issues.
        /// 
        /// Usage:
        ///   SetPrivateField(someComponent, "m_FieldName", newValue);
        /// </summary>
        public static void SetPrivateField(object obj, string fieldName, object value)
        {
            if (obj == null) return;

            var field = obj.GetType().GetField(fieldName,
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null)
            {
                Debug.LogWarning($"[DEBUG] Field '{fieldName}' not found on {obj.GetType().Name}");
                return;
            }

            field.SetValue(obj, value);
        }

        /// <summary>
        /// Gets a private property value from an object using reflection.
        /// </summary>
        public static T GetPrivateProperty<T>(object obj, string propertyName)
        {
            if (obj == null) return default;

            var prop = obj.GetType().GetProperty(propertyName,
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (prop == null)
            {
                Debug.LogWarning($"[DEBUG] Property '{propertyName}' not found on {obj.GetType().Name}");
                return default;
            }

            return (T)prop.GetValue(obj);
        }

        #endregion

        #region Key Bindings (Development)

        public void Update()
        {
            // Press F9 to dump the current scene hierarchy (development only)
            if (Input.GetKeyDown(KeyCode.F9))
            {
                Logger.LogInfo("=== DUMPING SCENE HIERARCHY ===");
                var roots = Core.currentScene.GetRootGameObjects();
                foreach (var go in roots)
                {
                    PrintHierarchy(go.transform, depth: 2);
                }
                Logger.LogInfo("=== END HIERARCHY DUMP ===");
            }

            // Press F10 to log components on the object under the mouse
            // (requires Physics2D raycasting — uncomment and adapt as needed)
            //
            // if (Input.GetKeyDown(KeyCode.F10))
            // {
            //     var mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            //     var hit = Physics2D.Raycast(mousePos, Vector2.zero);
            //     if (hit.collider != null)
            //     {
            //         PrintComponents(hit.collider.gameObject);
            //     }
            // }
        }

        #endregion

        #region Global Variable Monitoring

        /// <summary>
        /// Tracks changes to GameCreator global variables over time.
        /// Logs whenever a variable value changes.
        /// </summary>
        public class GlobalVariableChangeTracker
        {
            private Dictionary<string, object> previousValues = new Dictionary<string, object>();
            private string assetName;

            public GlobalVariableChangeTracker(string assetName)
            {
                this.assetName = assetName;
            }

            public void TrackVariable(string variableName, object currentValue)
            {
                if (!previousValues.ContainsKey(variableName))
                {
                    previousValues[variableName] = currentValue;
                    return;
                }

                var previousValue = previousValues[variableName];
                if (!Equals(previousValue, currentValue))
                {
                    Debug.Log($"[Global Variable Changed] {assetName}.{variableName}: {previousValue} -> {currentValue}");
                    previousValues[variableName] = currentValue;
                }
            }
        }

        /// <summary>
        /// Starts a coroutine that monitors all global variables for changes.
        /// Call from Update() or bind to a key for on-demand monitoring.
        /// </summary>
        public void StartMonitoringGlobalVariables()
        {
            if (!isMonitoring)
            {
                isMonitoring = true;
                monitoringCoroutine = StartCoroutine(MonitorGlobalVariablesCoroutine());
                Debug.Log("Started monitoring global variables");
            }
        }

        public void StopMonitoringGlobalVariables()
        {
            if (isMonitoring)
            {
                isMonitoring = false;
                if (monitoringCoroutine != null)
                {
                    StopCoroutine(monitoringCoroutine);
                    monitoringCoroutine = null;
                }
                Debug.Log("Stopped monitoring global variables");
            }
        }

        private IEnumerator MonitorGlobalVariablesCoroutine()
        {
            var waitInterval = new WaitForSeconds(monitoringInterval);

            while (isMonitoring)
            {
                MonitorGlobalVariableChanges();
                yield return waitInterval;
            }
        }

        /// <summary>
        /// Checks all GlobalNameVariables for value changes since last check.
        /// Uses reflection to access internal GameCreator variable storage.
        /// </summary>
        public void MonitorGlobalVariableChanges()
        {
            var manager = GlobalNameVariablesManager.Instance;
            if (manager == null) return;

            PropertyInfo valuesProp = typeof(GlobalNameVariablesManager).GetProperty(
                "Values",
                BindingFlags.NonPublic | BindingFlags.Instance
            );

            if (valuesProp == null) return;

            var values = valuesProp.GetValue(manager) as Dictionary<IdString, NameVariableRuntime>;
            if (values == null) return;

            var repo = TRepository<VariablesRepository>.Get;
            if (repo == null) return;

            foreach (var pair in values)
            {
                var asset = repo.Variables.GetNameVariablesAsset(pair.Key);
                string assetName = asset != null ? asset.name : $"Unknown Asset ({pair.Key})";

                if (!variableTrackers.TryGetValue(pair.Key, out var tracker))
                {
                    tracker = new GlobalVariableChangeTracker(assetName);
                    variableTrackers[pair.Key] = tracker;
                }

                PropertyInfo runtimeVarsProp = typeof(NameVariableRuntime).GetProperty(
                    "Variables",
                    BindingFlags.NonPublic | BindingFlags.Instance
                );

                if (runtimeVarsProp == null) continue;

                var variables = runtimeVarsProp.GetValue(pair.Value) as Dictionary<string, NameVariable>;
                if (variables == null) continue;

                foreach (var varPair in variables)
                {
                    object value = varPair.Value?.Value;
                    tracker.TrackVariable(varPair.Key, value);
                }
            }
        }

        #endregion

        #region Local Variable Inspection

        /// <summary>
        /// Retrieves all values from a LocalListVariables component on a GameObject.
        /// </summary>
        public static List<object> GetLocalListVariablesValues(GameObject targetGameObject)
        {
            if (targetGameObject == null)
            {
                Debug.LogError("Target GameObject is null");
                return new List<object>();
            }

            LocalListVariables localListVariables = targetGameObject.GetComponent<LocalListVariables>();
            if (localListVariables == null)
            {
                Debug.LogError($"LocalListVariables component not found on GameObject: {targetGameObject.name}");
                return new List<object>();
            }

            List<object> values = new List<object>();

            for (int i = 0; i < localListVariables.Count; i++)
            {
                object value = localListVariables.Get(i);
                values.Add(value);
            }

            Debug.Log($"Retrieved {values.Count} values from LocalListVariables on GameObject: {targetGameObject.name}");
            return values;
        }

        /// <summary>
        /// Deep-prints all values from a LocalListVariables component, including
        /// internal runtime data accessed via reflection.
        /// </summary>
        public static void PrintLocalListVariablesValues(GameObject targetGameObject)
        {
            if (targetGameObject == null)
            {
                Debug.LogError("Target GameObject is null");
                return;
            }

            LocalListVariables localListVariables = targetGameObject.GetComponent<LocalListVariables>();
            if (localListVariables == null)
            {
                Debug.LogError($"LocalListVariables component not found on GameObject: {targetGameObject.name}");
                return;
            }

            Debug.Log($"=== LocalListVariables values from GameObject: {targetGameObject.name} ===");
            Debug.Log($"Count: {localListVariables.Count}");
            Debug.Log($"TypeID: {localListVariables.TypeID}");

            FieldInfo runtimeField = typeof(LocalListVariables).GetField("m_Runtime", BindingFlags.NonPublic | BindingFlags.Instance);
            if (runtimeField != null)
            {
                var runtime = runtimeField.GetValue(localListVariables) as ListVariableRuntime;
                if (runtime != null)
                {
                    Debug.Log($"Runtime Count: {runtime.Count}");

                    if (runtime.Count == 0)
                    {
                        Debug.Log("Attempting to call OnStartup()...");
                        MethodInfo onStartupMethod = typeof(ListVariableRuntime).GetMethod("OnStartup", BindingFlags.Public | BindingFlags.Instance);
                        if (onStartupMethod != null)
                        {
                            onStartupMethod.Invoke(runtime, null);
                            Debug.Log($"Runtime Count after OnStartup: {runtime.Count}");
                        }
                    }

                    FieldInfo listField = typeof(ListVariableRuntime).GetField("m_List", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (listField != null)
                    {
                        var list = listField.GetValue(runtime);
                        Debug.Log($"m_List: {list}");

                        PropertyInfo lengthProp = list?.GetType().GetProperty("Length");
                        if (lengthProp != null)
                        {
                            int length = (int)lengthProp.GetValue(list);
                            Debug.Log($"m_List.Length: {length}");

                            for (int i = 0; i < length; i++)
                            {
                                MethodInfo getMethod = list.GetType().GetMethod("Get", new Type[] { typeof(int) });
                                if (getMethod != null)
                                {
                                    var item = getMethod.Invoke(list, new object[] { i });
                                    Debug.Log($"m_List[{i}]: {item}");
                                }
                            }
                        }

                        PropertyInfo typeIDProp = list?.GetType().GetProperty("TypeID");
                        if (typeIDProp != null)
                        {
                            var typeID = typeIDProp.GetValue(list);
                            Debug.Log($"m_List.TypeID: {typeID}");
                        }

                        FieldInfo[] listFields = list?.GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance);
                        if (listFields != null)
                        {
                            Debug.Log("IndexList internal fields:");
                            foreach (var field in listFields)
                            {
                                var fieldValue = field.GetValue(list);
                                Debug.Log($"  {field.Name}: {fieldValue}");
                            }
                        }
                    }

                    PropertyInfo variablesProp = typeof(ListVariableRuntime).GetProperty("Variables", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (variablesProp != null)
                    {
                        var variables = variablesProp.GetValue(runtime) as List<object>;
                        Debug.Log($"Variables list count: {variables?.Count ?? 0}");

                        if (variables != null && variables.Count > 0)
                        {
                            Debug.Log("Variables list contents:");
                            for (int i = 0; i < variables.Count; i++)
                            {
                                Debug.Log($"  Variables[{i}]: {variables[i]}");
                            }
                        }
                    }
                }
            }

            for (int i = 0; i < localListVariables.Count; i++)
            {
                object value = localListVariables.Get(i);
                Debug.Log($"Index {i}: {value}");
            }

            Debug.Log($"=== End of LocalListVariables (Total: {localListVariables.Count} values) ===");
        }

        #endregion

        #region Conditions & Triggers Inspection

        /// <summary>
        /// Prints all Conditions and Trigger components on a GameObject,
        /// including their branches, conditions, detector variables, and instructions.
        /// Useful for understanding GameCreator visual scripting logic.
        /// </summary>
        public static void PrintConditionsAndTriggers(GameObject targetGameObject)
        {
            if (targetGameObject == null)
            {
                Debug.LogError("Target GameObject is null");
                return;
            }

            void PrintDetectorVariableDetails(object obj, string indent = "        ")
            {
                if (obj == null) return;
                var type = obj.GetType();

                Debug.Log($"{indent}--- DETECTOR DETAILS FOR TYPE: {type.Name} ---");

                Type currentType = type;
                bool mVariableFound = false;
                bool mNameFound = false;

                while (currentType != null && currentType != typeof(object))
                {
                    Debug.Log($"{indent}  Searching fields on type: {currentType.Name}");
                    foreach (var field in currentType.GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    {
                        Debug.Log($"{indent}    Found field: {field.Name} (Declared in: {field.DeclaringType.Name})");
                        try
                        {
                            var fieldValue = field.GetValue(obj);
                            Debug.Log($"{indent}      Value: {fieldValue} (Type: {field.FieldType.Name})");

                            if (field.Name == "m_Variable")
                            {
                                mVariableFound = true;
                                if (fieldValue != null)
                                {
                                    var assetNameProp = fieldValue.GetType().GetProperty("name", BindingFlags.Public | BindingFlags.Instance);
                                    if (assetNameProp != null)
                                    {
                                        var assetName = assetNameProp.GetValue(fieldValue);
                                        Debug.Log($"{indent}        GLOBAL VARIABLE ASSET: {assetName}");
                                    }
                                    else
                                    {
                                        Debug.Log($"{indent}        GLOBAL VARIABLE ASSET (no 'name' property): {fieldValue}");
                                    }
                                }
                                else
                                {
                                    Debug.Log($"{indent}        GLOBAL VARIABLE ASSET: null");
                                }
                            }
                            else if (field.Name == "m_Name")
                            {
                                mNameFound = true;
                                if (fieldValue != null)
                                {
                                    var stringProp = fieldValue.GetType().GetProperty("String", BindingFlags.Public | BindingFlags.Instance);
                                    if (stringProp != null)
                                    {
                                        var variableName = stringProp.GetValue(fieldValue);
                                        Debug.Log($"{indent}        VARIABLE NAME (from m_Name.String): {variableName}");
                                    }
                                    else
                                    {
                                        Debug.Log($"{indent}        m_Name found but no 'String' property: {fieldValue.GetType().Name}");
                                    }
                                }
                                else
                                {
                                    Debug.Log($"{indent}        m_Name field value is null");
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning($"{indent}      Could not get value for {field.Name}: {e.Message}");
                        }
                    }
                    currentType = currentType.BaseType;
                }

                if (!mVariableFound)
                {
                    Debug.LogWarning($"{indent}Field 'm_Variable' was NOT found after full hierarchy scan.");
                }
                if (!mNameFound)
                {
                    Debug.LogWarning($"{indent}Field 'm_Name' was NOT found after full hierarchy scan.");
                }

                Debug.Log($"{indent}---------------------------------------------------");
            }

            void PrintInstructionListDetails(object instructionListObj, string indent = "        ")
            {
                if (instructionListObj == null) return;
                Debug.Log($"{indent}Instructions: {instructionListObj.GetType().Name}");

                var instructionsArrayField = instructionListObj.GetType().GetField("m_Instructions", BindingFlags.NonPublic | BindingFlags.Instance);
                if (instructionsArrayField != null)
                {
                    var instructionsArray = instructionsArrayField.GetValue(instructionListObj) as System.Collections.IEnumerable;
                    if (instructionsArray != null)
                    {
                        int instIdx = 0;
                        foreach (var instruction in instructionsArray)
                        {
                            if (instruction != null)
                            {
                                var instType = instruction.GetType();
                                var titleProp = instType.GetProperty("Title", BindingFlags.Public | BindingFlags.Instance);
                                string title = titleProp?.GetValue(instruction)?.ToString() ?? instType.Name;
                                Debug.Log($"{indent}  Instruction {instIdx}: {title} (Type: {instType.Name})");
                                foreach (var field in instType.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public))
                                {
                                    if (field.Name.StartsWith("m_"))
                                    {
                                        var fieldValue = field.GetValue(instruction);
                                        Debug.Log($"{indent}    {field.Name}: {fieldValue}");
                                    }
                                }
                            }
                            else
                            {
                                Debug.Log($"{indent}  Instruction {instIdx}: null");
                            }
                            instIdx++;
                        }
                    }
                    else
                    {
                        Debug.Log($"{indent}  m_Instructions array is null or not IEnumerable.");
                    }
                }
                else
                {
                    Debug.Log($"{indent}  Field 'm_Instructions' not found on InstructionList.");
                }
            }

            // Print all Conditions
            var conditionsComponents = targetGameObject.GetComponents<MonoBehaviour>()
                .Where(c => c != null && c.GetType().Name == "Conditions");
            foreach (var cond in conditionsComponents)
            {
                Debug.Log($"Found Conditions component on {targetGameObject.name}");
                var branchesField = cond.GetType().GetField("m_Branches", BindingFlags.NonPublic | BindingFlags.Instance);
                if (branchesField != null)
                {
                    var branches = branchesField.GetValue(cond);
                    Debug.Log($"  m_Branches: {branches.GetType().Name}");

                    if (branches != null)
                    {
                        PropertyInfo lengthProp = branches.GetType().GetProperty("Length", BindingFlags.Public | BindingFlags.Instance);
                        if (lengthProp != null)
                        {
                            int branchListLength = (int)lengthProp.GetValue(branches);
                            Debug.Log($"  BranchList Length: {branchListLength}");
                        }

                        var branchesArrayField = branches.GetType().GetField("m_Branches", BindingFlags.NonPublic | BindingFlags.Instance);
                        if (branchesArrayField != null)
                        {
                            var branchesArray = branchesArrayField.GetValue(branches) as System.Collections.IEnumerable;
                            if (branchesArray != null)
                            {
                                int branchIdx = 0;
                                foreach (var branch in branchesArray)
                                {
                                    if (branch != null)
                                    {
                                        Debug.Log($"    Branch {branchIdx}: {branch.GetType().Name}");

                                        // List ALL fields on the Branch object
                                        Debug.Log($"      === ALL FIELDS ON BRANCH {branchIdx} ===");
                                        Type currentBranchType = branch.GetType();
                                        while (currentBranchType != null && currentBranchType != typeof(object))
                                        {
                                            Debug.Log($"      Fields declared in {currentBranchType.Name}:");
                                            var allFields = currentBranchType.GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                                            if (allFields.Length == 0)
                                            {
                                                Debug.Log($"        (No fields declared in this type)");
                                            }
                                            else
                                            {
                                                foreach (var field in allFields)
                                                {
                                                    try
                                                    {
                                                        var fieldValue = field.GetValue(branch);
                                                        Debug.Log($"        {field.Name}: {fieldValue} (Type: {field.FieldType.Name}, Access: {(field.IsPrivate ? "Private" : field.IsPublic ? "Public" : "Other")})");
                                                    }
                                                    catch (Exception e)
                                                    {
                                                        Debug.Log($"        {field.Name}: ERROR - {e.Message}");
                                                    }
                                                }
                                            }
                                            currentBranchType = currentBranchType.BaseType;
                                        }
                                        Debug.Log($"      === END FIELDS ON BRANCH {branchIdx} ===");

                                        // Print condition within the branch
                                        var conditionField = branch.GetType().GetField("m_Condition", BindingFlags.NonPublic | BindingFlags.Instance);
                                        if (conditionField != null)
                                        {
                                            var condition = conditionField.GetValue(branch);
                                            if (condition != null)
                                            {
                                                Debug.Log($"      Condition: {condition.GetType().Name}");
                                                if (condition.GetType().Name.Contains("DetectorGlobalNameVariable") || condition.GetType().IsSubclassOf(typeof(GameCreator.Runtime.Variables.TDetectorNameVariable<GameCreator.Runtime.Variables.GlobalNameVariables>)))
                                                {
                                                    PrintDetectorVariableDetails(condition, "        ");
                                                }
                                                else
                                                {
                                                    foreach (var field in condition.GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                                                    {
                                                        var fieldValue = field.GetValue(condition);
                                                        Debug.Log($"        {field.Name}: {fieldValue} (Type: {field.FieldType.Name})");
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                Debug.Log($"      Condition for Branch {branchIdx} is null");
                                            }
                                        }
                                        else
                                        {
                                            Debug.Log($"      Field 'm_Condition' not found on Branch for Branch {branchIdx}.");
                                        }

                                        // Print instructions within the branch
                                        var instructionListField = branch.GetType().GetField("m_InstructionList", BindingFlags.NonPublic | BindingFlags.Instance);
                                        if (instructionListField != null)
                                        {
                                            var instructionList = instructionListField.GetValue(branch);
                                            PrintInstructionListDetails(instructionList, "        ");
                                        }
                                        else
                                        {
                                            Debug.Log($"      Field 'm_InstructionList' not found on Branch for Branch {branchIdx}.");
                                        }
                                    }
                                    else
                                    {
                                        Debug.Log($"    Branch {branchIdx}: null");
                                    }
                                    branchIdx++;
                                }
                            }
                        }
                    }
                }
            }

            // Print all Triggers
            var triggerComponents = targetGameObject.GetComponents<MonoBehaviour>()
                .Where(c => c != null && c.GetType().Name == "Trigger");
            foreach (var trig in triggerComponents)
            {
                Debug.Log($"Found Trigger component on {targetGameObject.name}");
                var instructionsField = trig.GetType().GetField("m_Instructions", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
                if (instructionsField != null)
                {
                    Debug.Log($"  Found m_Instructions field on Trigger. Declared in: {instructionsField.DeclaringType.Name}");
                    var instructions = instructionsField.GetValue(trig);
                    if (instructions != null)
                    {
                        PrintInstructionListDetails(instructions, "  ");
                    }
                }

                var eventField = trig.GetType().GetField("m_TriggerEvent", BindingFlags.NonPublic | BindingFlags.Instance);
                if (eventField != null)
                {
                    var triggerEvent = eventField.GetValue(trig);
                    Debug.Log($"  m_TriggerEvent: {triggerEvent.GetType().Name}");

                    if (triggerEvent != null)
                    {
                        var eventType = triggerEvent.GetType();
                        var eventFields = eventType.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
                        foreach (var field in eventFields)
                        {
                            var value = field.GetValue(triggerEvent);
                            Debug.Log($"      {field.Name}: {value}");
                            if (value != null && (value.GetType().Name.Contains("DetectorGlobalNameVariable") || value.GetType().IsSubclassOf(typeof(GameCreator.Runtime.Variables.TDetectorNameVariable<GameCreator.Runtime.Variables.GlobalNameVariables>))))
                            {
                                PrintDetectorVariableDetails(value, "        ");
                            }
                        }
                    }
                }
            }
        }

        #endregion

        #region Dialogue Inspection

        /// <summary>
        /// Prints dialogue structure: roles, actors (name/description/asset),
        /// root IDs, and node details (text, type, acting info).
        /// </summary>
        public static void PrintDialogueComponentInfo(GameObject targetGameObject)
        {
            if (targetGameObject == null)
            {
                Debug.LogError("Target GameObject is null");
                return;
            }

            var dialogue = targetGameObject.GetComponent(typeof(GameCreator.Runtime.Dialogue.Dialogue));
            if (dialogue == null)
            {
                Debug.Log($"No Dialogue component found on {targetGameObject.name}");
                return;
            }

            Debug.Log($"=== Dialogue Component Info for {targetGameObject.name} ===");

            var dialogueType = dialogue.GetType();
            var storyProp = dialogueType.GetProperty("Story", BindingFlags.Public | BindingFlags.Instance);
            var story = storyProp?.GetValue(dialogue);
            if (story == null)
            {
                Debug.Log("Dialogue.Story is null");
                return;
            }

            var storyType = story.GetType();
            var contentProp = storyType.GetProperty("Content", BindingFlags.Public | BindingFlags.Instance);
            var content = contentProp?.GetValue(story);
            if (content == null)
            {
                Debug.Log("Story.Content is null");
                return;
            }

            var contentType = content.GetType();

            // Print Roles
            var rolesField = contentType.GetField("m_Roles", BindingFlags.NonPublic | BindingFlags.Instance);
            var roles = rolesField?.GetValue(content) as Array;
            Debug.Log("--- Roles ---");
            if (roles != null)
            {
                int idx = 0;
                foreach (var roleObj in roles)
                {
                    if (roleObj == null) continue;
                    var roleType = roleObj.GetType();
                    var actorField = roleType.GetField("m_Actor", BindingFlags.NonPublic | BindingFlags.Instance);
                    var targetField = roleType.GetField("m_Target", BindingFlags.NonPublic | BindingFlags.Instance);
                    var actor = actorField?.GetValue(roleObj);
                    var target = targetField?.GetValue(roleObj);

                    string actorName = "(null)";
                    string actorDesc = "(null)";
                    string actorAssetName = "(null)";
                    if (actor != null)
                    {
                        var actantField = actor.GetType().GetField("m_Actant", BindingFlags.NonPublic | BindingFlags.Instance);
                        var actant = actantField?.GetValue(actor);
                        if (actant != null)
                        {
                            var getNameMethod = actant.GetType().GetMethod("GetName", BindingFlags.Public | BindingFlags.Instance);
                            var getDescMethod = actant.GetType().GetMethod("GetDescription", BindingFlags.Public | BindingFlags.Instance);
                            actorName = getNameMethod?.Invoke(actant, new object[] { null }) as string ?? "(no name)";
                            actorDesc = getDescMethod?.Invoke(actant, new object[] { null }) as string ?? "(no desc)";
                        }
                        var nameProp = actor.GetType().GetProperty("name", BindingFlags.Public | BindingFlags.Instance);
                        actorAssetName = nameProp?.GetValue(actor) as string ?? "(no asset name)";
                    }

                    string targetDesc = "(null)";
                    if (target != null)
                    {
                        targetDesc = target.ToString();
                    }

                    Debug.Log($"Role {idx}: Actor Asset='{actorAssetName}', Name='{actorName}', Desc='{actorDesc}', Target={targetDesc}");
                    idx++;
                }
            }
            else
            {
                Debug.Log("No roles found.");
            }

            // Print RootIds and nodes
            var rootIdsProp = contentType.GetProperty("RootIds", BindingFlags.Public | BindingFlags.Instance);
            var rootIds = rootIdsProp?.GetValue(content) as int[];
            if (rootIds != null)
            {
                Debug.Log($"RootIds: [{string.Join(", ", rootIds)}]");
            }

            var getNodeMethod = contentType.GetMethod("Get", BindingFlags.Public | BindingFlags.Instance);
            if (getNodeMethod != null && rootIds != null)
            {
                var visitedNodes = new HashSet<int>();
                foreach (var nodeId in rootIds)
                {
                    PrintDialogueNodeRecursive(content, story, contentType, getNodeMethod, nodeId, 0, visitedNodes);
                }
            }

            Debug.Log($"=== End Dialogue Component Info for {targetGameObject.name} ===");
        }

        /// <summary>
        /// Recursively prints a dialogue node and all its children.
        /// </summary>
        private static void PrintDialogueNodeRecursive(object content, object story, Type contentType, MethodInfo getNodeMethod, int nodeId, int depth, HashSet<int> visitedNodes)
        {
            if (visitedNodes.Contains(nodeId))
            {
                return;
            }

            visitedNodes.Add(nodeId);

            var node = getNodeMethod.Invoke(content, new object[] { nodeId });
            if (node == null)
            {
                return;
            }

            string indent = new string(' ', depth * 2);
            Debug.Log($"{indent}--- Node {nodeId} ---");

            var nodeType = node.GetType();

            var textField = nodeType.GetField("m_Text", BindingFlags.NonPublic | BindingFlags.Instance);
            string nodeText = textField?.GetValue(node)?.ToString() ?? "(no text)";
            Debug.Log($"{indent}  Text: {nodeText}");

            var nodeTypeField = nodeType.GetField("m_NodeType", BindingFlags.NonPublic | BindingFlags.Instance);
            Debug.Log($"{indent}  NodeType: {nodeTypeField?.GetValue(node)}");

            var actingField = nodeType.GetField("m_Acting", BindingFlags.NonPublic | BindingFlags.Instance);
            var acting = actingField?.GetValue(node);
            if (acting != null)
            {
                var actingType = acting.GetType();
                var actorField = actingType.GetField("m_Actor", BindingFlags.NonPublic | BindingFlags.Instance);
                var exprField = actingType.GetField("m_Expression", BindingFlags.NonPublic | BindingFlags.Instance);
                var portraitField = actingType.GetField("m_Portrait", BindingFlags.NonPublic | BindingFlags.Instance);

                var actor = actorField?.GetValue(acting);
                int exprIdx = exprField != null ? (int)exprField.GetValue(acting) : -1;
                var portrait = portraitField?.GetValue(acting);

                string actorName = "(null)";
                string actorDesc = "(null)";
                string actorAssetName = "(null)";
                string exprName = "(unknown)";
                if (actor != null)
                {
                    var actantField = actor.GetType().GetField("m_Actant", BindingFlags.NonPublic | BindingFlags.Instance);
                    var actant = actantField?.GetValue(actor);
                    if (actant != null)
                    {
                        var getNameMethod = actant.GetType().GetMethod("GetName", BindingFlags.Public | BindingFlags.Instance);
                        var getDescMethod = actant.GetType().GetMethod("GetDescription", BindingFlags.Public | BindingFlags.Instance);
                        actorName = getNameMethod?.Invoke(actant, new object[] { null }) as string ?? "(no name)";
                        actorDesc = getDescMethod?.Invoke(actant, new object[] { null }) as string ?? "(no desc)";
                    }
                    var nameProp = actor.GetType().GetProperty("name", BindingFlags.Public | BindingFlags.Instance);
                    actorAssetName = nameProp?.GetValue(actor) as string ?? "(no asset name)";

                    var expressionsField = actor.GetType().GetField("m_Expressions", BindingFlags.NonPublic | BindingFlags.Instance);
                    var expressions = expressionsField?.GetValue(actor);
                    if (expressions != null)
                    {
                        var fromIndexMethod = expressions.GetType().GetMethod("FromIndex", BindingFlags.Public | BindingFlags.Instance);
                        var exprObj = fromIndexMethod?.Invoke(expressions, new object[] { exprIdx });
                        if (exprObj != null)
                        {
                            var exprNameProp = exprObj.GetType().GetProperty("name", BindingFlags.Public | BindingFlags.Instance);
                            exprName = exprNameProp?.GetValue(exprObj) as string ?? exprObj.ToString();
                        }
                    }
                }

                Debug.Log($"{indent}  Acting: Actor Asset='{actorAssetName}', Name='{actorName}', Desc='{actorDesc}', ExpressionIdx={exprIdx}, ExpressionName={exprName}, Portrait={portrait}");
            }

            // Recurse into child nodes
            var childrenMethod = contentType.GetMethod("Children", BindingFlags.Public | BindingFlags.Instance);
            if (childrenMethod != null)
            {
                try
                {
                    var childNodeIds = childrenMethod.Invoke(content, new object[] { nodeId }) as List<int>;
                    if (childNodeIds != null && childNodeIds.Count > 0)
                    {
                        Debug.Log($"{indent}  Child Nodes: [{string.Join(", ", childNodeIds)}]");
                        foreach (var childNodeId in childNodeIds)
                        {
                            PrintDialogueNodeRecursive(content, story, contentType, getNodeMethod, childNodeId, depth + 1, visitedNodes);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"{indent}  Could not get child nodes: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Deep-prints a Dialogue component using recursive object inspection.
        /// Also prints conditions on each dialogue node.
        /// </summary>
        public static void PrintDialogueComponentDeep(GameObject targetGameObject, int maxDepth = 4)
        {
            if (targetGameObject == null)
            {
                Debug.LogError("Target GameObject is null");
                return;
            }

            var dialogue = targetGameObject.GetComponent(typeof(GameCreator.Runtime.Dialogue.Dialogue));
            if (dialogue == null)
            {
                Debug.Log($"No Dialogue component found on {targetGameObject.name}");
                return;
            }

            Debug.Log($"=== DEEP Dialogue Component Info for {targetGameObject.name} ===");
            PrintObjectRecursive(dialogue, "Dialogue", 0, maxDepth, new HashSet<object>());

            PrintDialogueNodeConditions(dialogue);

            Debug.Log($"=== END DEEP Dialogue Component Info for {targetGameObject.name} ===");
        }

        /// <summary>
        /// Prints conditions for all nodes in a Dialogue component.
        /// Accesses the internal m_Data dictionary of the dialogue tree.
        /// </summary>
        private static void PrintDialogueNodeConditions(object dialogue)
        {
            if (dialogue == null) return;

            Debug.Log("\n=== DIALOGUE NODE CONDITIONS ===");

            var storyProp = dialogue.GetType().GetProperty("Story", BindingFlags.Public | BindingFlags.Instance);
            var story = storyProp?.GetValue(dialogue);
            if (story == null)
            {
                Debug.Log("Story is null");
                return;
            }

            var contentProp = story.GetType().GetProperty("Content", BindingFlags.Public | BindingFlags.Instance);
            var content = contentProp?.GetValue(story);
            if (content == null)
            {
                Debug.Log("Content is null");
                return;
            }

            var dataField = content.GetType().GetField("m_Data", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
            if (dataField == null)
            {
                Debug.Log("m_Data field not found on Content");
                return;
            }

            var data = dataField.GetValue(content) as System.Collections.IDictionary;
            if (data == null)
            {
                Debug.Log("m_Data is null or not a dictionary");
                return;
            }

            Debug.Log($"Total nodes in dialogue: {data.Count}");

            foreach (System.Collections.DictionaryEntry entry in data)
            {
                int nodeId = (int)entry.Key;
                var treeDataItem = entry.Value;

                var valueProp = treeDataItem?.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
                var node = valueProp?.GetValue(treeDataItem);

                if (node == null)
                {
                    Debug.Log($"\n--- Node {nodeId}: null ---");
                    continue;
                }

                var textProp = node.GetType().GetProperty("Text", BindingFlags.Public | BindingFlags.Instance);
                string nodeText = textProp?.GetValue(node)?.ToString() ?? "(no text)";

                if (nodeText.Length > 50)
                    nodeText = nodeText.Substring(0, 47) + "...";

                Debug.Log($"\n--- Node {nodeId}: \"{nodeText}\" ---");

                var conditionsField = node.GetType().GetField("m_Conditions", BindingFlags.NonPublic | BindingFlags.Instance);
                if (conditionsField == null)
                {
                    Debug.Log("  m_Conditions field not found");
                    continue;
                }

                var runConditionsList = conditionsField.GetValue(node);
                if (runConditionsList == null)
                {
                    Debug.Log("  m_Conditions: null");
                    continue;
                }

                var conditionListField = runConditionsList.GetType().GetField("m_Conditions", BindingFlags.NonPublic | BindingFlags.Instance);
                if (conditionListField == null)
                {
                    Debug.Log("  ConditionList field not found in RunConditionsList");
                    continue;
                }

                var conditionList = conditionListField.GetValue(runConditionsList);
                if (conditionList == null)
                {
                    Debug.Log("  ConditionList: null");
                    continue;
                }

                var lengthProp = conditionList.GetType().GetProperty("Length", BindingFlags.Public | BindingFlags.Instance);
                int conditionCount = lengthProp != null ? (int)lengthProp.GetValue(conditionList) : 0;

                if (conditionCount == 0)
                {
                    Debug.Log("  Conditions: (none)");
                    continue;
                }

                Debug.Log($"  Conditions ({conditionCount}):");

                var conditionsArrayField = conditionList.GetType().GetField("m_Conditions", BindingFlags.NonPublic | BindingFlags.Instance);
                if (conditionsArrayField == null)
                {
                    Debug.Log("    Could not access conditions array");
                    continue;
                }

                var conditionsArray = conditionsArrayField.GetValue(conditionList) as Array;
                if (conditionsArray == null)
                {
                    Debug.Log("    Conditions array is null");
                    continue;
                }

                int condIdx = 0;
                foreach (var condition in conditionsArray)
                {
                    if (condition == null)
                    {
                        Debug.Log($"    [{condIdx}]: null");
                        condIdx++;
                        continue;
                    }

                    var condType = condition.GetType();

                    var titleProp = condType.GetProperty("Title", BindingFlags.Public | BindingFlags.Instance);
                    string title = titleProp?.GetValue(condition)?.ToString() ?? condType.Name;

                    var signField = condType.GetField("m_Sign", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
                    bool sign = signField != null ? (bool)signField.GetValue(condition) : true;
                    string signText = sign ? "" : " (NEGATED)";

                    Debug.Log($"    [{condIdx}]: {title}{signText} (Type: {condType.Name})");

                    PrintConditionDetails(condition, "      ");

                    condIdx++;
                }
            }

            Debug.Log("\n=== END DIALOGUE NODE CONDITIONS ===");
        }

        /// <summary>
        /// Prints details of a condition's private fields.
        /// </summary>
        private static void PrintConditionDetails(object condition, string indent)
        {
            if (condition == null) return;

            var condType = condition.GetType();
            var fields = condType.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);

            foreach (var field in fields)
            {
                if (field.Name == "m_Sign" || field.Name == "m_IsEnabled" || field.Name == "m_Breakpoint")
                    continue;

                if (field.Name.StartsWith("m_"))
                {
                    try
                    {
                        var value = field.GetValue(condition);
                        string valueStr = GetConditionFieldValueString(value);
                        Debug.Log($"{indent}{field.Name}: {valueStr}");
                    }
                    catch (Exception ex)
                    {
                        Debug.Log($"{indent}{field.Name}: (error reading: {ex.Message})");
                    }
                }
            }
        }

        /// <summary>
        /// Converts a condition field value to a readable string, handling
        /// GameCreator property wrappers, Unity Objects, and variable references.
        /// </summary>
        private static string GetConditionFieldValueString(object value)
        {
            if (value == null) return "null";

            var type = value.GetType();

            if (type.IsPrimitive || value is string || value is decimal)
                return value.ToString();

            if (type.IsEnum)
                return $"{value} ({type.Name})";

            if (value is UnityEngine.Object unityObj)
                return $"{type.Name} (name='{unityObj.name}')";

            var stringProp = type.GetProperty("String", BindingFlags.Public | BindingFlags.Instance);
            if (stringProp != null)
            {
                try
                {
                    var str = stringProp.GetValue(value);
                    if (str != null) return str.ToString();
                }
                catch { }
            }

            var valueProp = type.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
            if (valueProp != null)
            {
                try
                {
                    var val = valueProp.GetValue(value);
                    if (val != null) return $"{val} ({type.Name})";
                }
                catch { }
            }

            if (type.Name.Contains("GlobalNameVariable") || type.Name.Contains("LocalNameVariable"))
            {
                var assetField = type.GetField("m_Variable", BindingFlags.NonPublic | BindingFlags.Instance);
                if (assetField != null)
                {
                    var asset = assetField.GetValue(value);
                    if (asset is UnityEngine.Object assetObj)
                        return $"{type.Name} -> {assetObj.name}";
                }

                var nameField = type.GetField("m_Name", BindingFlags.NonPublic | BindingFlags.Instance);
                if (nameField != null)
                {
                    var nameVal = nameField.GetValue(value);
                    var nameProp = nameVal?.GetType().GetProperty("String", BindingFlags.Public | BindingFlags.Instance);
                    if (nameProp != null)
                    {
                        var nameStr = nameProp.GetValue(nameVal);
                        if (nameStr != null) return $"{type.Name} -> Variable: {nameStr}";
                    }
                }
            }

            return $"({type.Name})";
        }

        #endregion

        #region Deep Object Inspection

        /// <summary>
        /// Recursively prints an object's fields and properties with depth limiting.
        /// Handles GameObjects, Components, Unity Objects, primitives, and collections.
        /// </summary>
        private static void PrintObjectRecursive(object obj, string label, int depth, int maxDepth, HashSet<object> visited)
        {
            if (obj == null)
            {
                Debug.Log($"{new string(' ', depth * 2)}{label}: null");
                return;
            }
            if (visited.Contains(obj))
            {
                Debug.Log($"{new string(' ', depth * 2)}{label}: (already printed, skipping to avoid recursion)");
                return;
            }
            Type type = obj.GetType();
            string indent = new string(' ', depth * 2);

            if (obj is UnityEngine.GameObject go)
            {
                Debug.Log($"{indent}{label}: GameObject name='{go.name}' tag='{go.tag}' layer={go.layer}");
                return;
            }

            if (obj is UnityEngine.Component comp && !(obj is MonoBehaviour))
            {
                Debug.Log($"{indent}{label}: {type.Name} (Component) on GameObject='{comp.gameObject.name}'");
                return;
            }

            if (obj is UnityEngine.Object unityObj && !(obj is MonoBehaviour) && !(obj is ScriptableObject))
            {
                Debug.Log($"{indent}{label}: {type.Name} (Unity Object) name='{unityObj.name}'");
                return;
            }

            if (type.IsPrimitive || obj is string || obj is decimal || obj is Enum)
            {
                Debug.Log($"{indent}{label}: {obj} ({type.Name})");
                return;
            }

            if (obj is System.Collections.IEnumerable enumerable && !(obj is string))
            {
                Debug.Log($"{indent}{label}: {type.Name} (IEnumerable)");
                int idx = 0;
                foreach (var item in enumerable)
                {
                    if (idx > 4)
                    {
                        Debug.Log($"{indent}  ... (truncated)");
                        break;
                    }
                    PrintObjectRecursive(item, $"[{idx}]", depth + 1, maxDepth, visited);
                    idx++;
                }
                return;
            }

            bool alwaysPrintFields = type.FullName == "GameCreator.Runtime.Dialogue.Role"
                || type.FullName == "GameCreator.Runtime.Dialogue.Actor"
                || type.FullName == "GameCreator.Runtime.Dialogue.Actant"
                || type.IsSubclassOf(typeof(ScriptableObject))
                || type.IsSubclassOf(typeof(MonoBehaviour));

            if (depth >= maxDepth && !alwaysPrintFields)
            {
                Debug.Log($"{indent}{label}: (max depth reached)");
                return;
            }

            visited.Add(obj);

            Debug.Log($"{indent}{label}: {type.FullName}");

            var fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
            foreach (var field in fields)
            {
                object value = null;
                try { value = field.GetValue(obj); }
                catch { value = "(unreadable)"; }
                PrintObjectRecursive(value, field.Name, depth + 1, maxDepth, visited);
            }

            var props = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy)
                .Where(p => p.GetIndexParameters().Length == 0 && p.Name != "hideFlags");
            foreach (var prop in props)
            {
                object value = null;
                try { value = prop.GetValue(obj); }
                catch { value = "(unreadable)"; }
                PrintObjectRecursive(value, prop.Name, depth + 1, maxDepth, visited);
            }
        }

        #endregion

        #region Actor Expression Inspection

        /// <summary>
        /// Prints all expressions for an Actor, including sprite info,
        /// speech skin, and OnStart/OnEnd instructions.
        /// </summary>
        public static void PrintAllActorExpressions(Actor actor)
        {
            if (actor == null)
            {
                Debug.Log("[PrintAllActorExpressions] Actor is null.");
                return;
            }

            var expressions = actor.GetType().GetField("m_Expressions", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(actor);
            if (expressions == null)
            {
                Debug.Log($"[PrintAllActorExpressions] No expressions found for actor: {actor.name}");
                return;
            }

            var lengthProp = expressions.GetType().GetProperty("Length", BindingFlags.Public | BindingFlags.Instance);
            int length = (int)(lengthProp?.GetValue(expressions) ?? 0);

            var fromIndexMethod = expressions.GetType().GetMethod("FromIndex", BindingFlags.Public | BindingFlags.Instance);

            Debug.Log($"[PrintAllActorExpressions] Expressions for actor: {actor.name} (Total: {length})");
            for (int i = 0; i < length; i++)
            {
                var expression = fromIndexMethod.Invoke(expressions, new object[] { i });
                if (expression != null)
                {
                    var idProp = expression.GetType().GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
                    var id = idProp?.GetValue(expression)?.ToString() ?? "(null)";

                    // Sprite
                    var spriteField = expression.GetType().GetField("m_Sprite", BindingFlags.NonPublic | BindingFlags.Instance);
                    var spriteObj = spriteField?.GetValue(expression);
                    string spriteInfo = "(null)";
                    if (spriteObj != null)
                    {
                        var getMethod = spriteObj.GetType().GetMethod("Get", new[] { typeof(GameCreator.Runtime.Common.Args) });
                        if (getMethod != null)
                        {
                            var sprite = getMethod.Invoke(spriteObj, new object[] { null });
                            spriteInfo = sprite != null ? sprite.ToString() : "(null)";
                        }
                    }

                    // Speech Skin
                    var speechSkinField = expression.GetType().GetField("m_OverrideSpeechSkin", BindingFlags.NonPublic | BindingFlags.Instance);
                    var speechSkin = speechSkinField?.GetValue(expression);
                    string speechSkinInfo = "(none)";
                    if (speechSkin != null)
                    {
                        var prefabProp = speechSkin.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
                        var prefab = prefabProp?.GetValue(speechSkin) as GameObject;
                        speechSkinInfo = prefab != null ? prefab.name : "(has SpeechSkin, prefab is null)";
                    }

                    // On Start Instructions
                    var onStartField = expression.GetType().GetField("m_InstructionsOnStart", BindingFlags.NonPublic | BindingFlags.Instance);
                    var onStart = onStartField?.GetValue(expression);
                    string onStartInfo = "(none)";
                    if (onStart != null)
                    {
                        onStartInfo = FormatExpressionInstructions(onStart);
                    }

                    // On End Instructions
                    var onEndField = expression.GetType().GetField("m_InstructionsOnEnd", BindingFlags.NonPublic | BindingFlags.Instance);
                    var onEnd = onEndField?.GetValue(expression);
                    string onEndInfo = "(none)";
                    if (onEnd != null)
                    {
                        onEndInfo = FormatExpressionInstructions(onEnd);
                    }

                    Debug.Log($"  Expression {i}: ID='{id}', Sprite={spriteInfo}\n    SpeechSkin: {speechSkinInfo}\n    OnStart: {onStartInfo}\n    OnEnd: {onEndInfo}");
                }
                else
                {
                    Debug.Log($"  Expression {i}: (null)");
                }
            }
        }

        /// <summary>
        /// Formats instruction list details for expression OnStart/OnEnd.
        /// </summary>
        private static string FormatExpressionInstructions(object instructionContainer)
        {
            var instrListField = instructionContainer.GetType().GetField("m_Instructions", BindingFlags.NonPublic | BindingFlags.Instance);
            var instrList = instrListField?.GetValue(instructionContainer);
            if (instrList == null) return "(none)";

            var instrLengthProp = instrList.GetType().GetProperty("Length", BindingFlags.Public | BindingFlags.Instance);
            int instrLength = (int)(instrLengthProp?.GetValue(instrList) ?? 0);
            string info = $"{instrLength} instruction(s)";

            for (int j = 0; j < instrLength; j++)
            {
                var getInstrMethod = instrList.GetType().GetMethod("Get", new[] { typeof(int) });
                var instr = getInstrMethod?.Invoke(instrList, new object[] { j });
                if (instr != null)
                {
                    info += $"\n      [{j}] {instr.GetType().Name}: {instr}";
                }
            }

            return info;
        }

        /// <summary>
        /// Finds a specific actor by name in a Dialogue component and prints all their expressions.
        /// </summary>
        public static void PrintAllActorExpressionsFromDialogue(GameObject dialogueGO, string actorName)
        {
            if (dialogueGO == null)
            {
                Debug.LogWarning("[PrintAllActorExpressionsFromDialogue] dialogueGO is null.");
                return;
            }

            var dialogue = dialogueGO.GetComponent(typeof(GameCreator.Runtime.Dialogue.Dialogue));
            if (dialogue == null)
            {
                Debug.LogWarning($"[PrintAllActorExpressionsFromDialogue] Dialogue component not found on {dialogueGO.name}.");
                return;
            }

            var storyProp = dialogue.GetType().GetProperty("Story", BindingFlags.Public | BindingFlags.Instance);
            var story = storyProp?.GetValue(dialogue);
            var contentProp = story?.GetType().GetProperty("Content", BindingFlags.Public | BindingFlags.Instance);
            var content = contentProp?.GetValue(story);

            var rolesField = content?.GetType().GetField("m_Roles", BindingFlags.NonPublic | BindingFlags.Instance);
            var roles = rolesField?.GetValue(content) as Array;
            if (roles == null)
            {
                Debug.LogWarning($"[PrintAllActorExpressionsFromDialogue] No roles found in dialogue content for {dialogueGO.name}.");
                return;
            }

            foreach (var roleObj in roles)
            {
                var actorField = roleObj.GetType().GetField("m_Actor", BindingFlags.NonPublic | BindingFlags.Instance);
                var actor = actorField?.GetValue(roleObj) as Actor;
                if (actor != null)
                {
                    var nameProp = actor.GetType().GetProperty("name", BindingFlags.Public | BindingFlags.Instance);
                    string thisActorName = nameProp?.GetValue(actor) as string;
                    if (thisActorName == actorName)
                    {
                        Debug.Log($"[PrintAllActorExpressionsFromDialogue] Found actor '{actorName}' in dialogue '{dialogueGO.name}'.");
                        PrintAllActorExpressions(actor);
                        return;
                    }
                }
            }
            Debug.LogWarning($"[PrintAllActorExpressionsFromDialogue] Actor '{actorName}' not found in dialogue '{dialogueGO.name}'.");
        }

        #endregion
    }
}
