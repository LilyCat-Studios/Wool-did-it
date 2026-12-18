using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Veridian.Perspective.TerrainMerger.Core;

namespace Veridian.Perspective.TerrainMerger.Editor
{
    public class MergerWindow : EditorWindow
    {
        private Vector2 scrollPosition;

        // Smart Output Pathing
        private bool useSmartPathing = true;
        private string customOutputFolder = "Assets/TerrainData/";

        private bool isProcessing = false;
        private float currentProgress = 0f;
        private string processStatus = "Ready.";
        private CancellationTokenSource cancellationTokenSource;
        private double lastProgressUpdateTime = 0;

        private List<Terrain> sourceTerrains = new List<Terrain>();
        private MergerConfiguration configuration = MergerConfiguration.Default(new MergerBounds(0, 1000, 0, 1000));
        private bool disableSourceAfterMerge = true;

        private static readonly int[] StandardResOptions = { 16, 32, 64, 128, 256, 512, 1024, 2048, 4096 };
        private static string[] StandardResLabels;

        private GUIStyle headerStyle;
        private GUIStyle panelStyle;

        private const string SessionStateRevertKey = "Veridian_TerrainMerger_MergeRevertState";

        // Custom Domain-Reload Safe Revert Cache 
        // Employs GlobalObjectId strings to survive Assembly recompilation
        [Serializable]
        private class MergeRevertData
        {
            public List<string> GeneratedAssetPaths = new List<string>();
            public List<string> DisabledTerrainGlobalIds = new List<string>();
            public string MergedGameObjectGlobalId;
        }

        private MergeRevertData lastMergeRevertData;

        [MenuItem("Tools/Veridian/Terrain Merger")]
        public static void ShowWindow()
        {
            var window = GetWindow<MergerWindow>("Terrain Merger");
            window.minSize = new Vector2(380, 600);
        }

        private void OnEnable()
        {
            StandardResLabels = Array.ConvertAll(StandardResOptions, x => x.ToString());

            // Resurrect Revert State from Editor memory if script reloads occurred
            string revertJson = SessionState.GetString(SessionStateRevertKey, string.Empty);
            if (!string.IsNullOrEmpty(revertJson))
            {
                lastMergeRevertData = JsonUtility.FromJson<MergeRevertData>(revertJson);
            }

            if (Selection.activeGameObject && Selection.activeGameObject.TryGetComponent<Terrain>(out var terrain))
            {
                if (!sourceTerrains.Contains(terrain))
                {
                    sourceTerrains.Add(terrain);
                    CalculateMergerBounds();
                }
            }

            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            CancelProcessing();
            EditorUtility.ClearProgressBar();
        }

        private void OnDestroy()
        {
            CancelProcessing();
            EditorUtility.ClearProgressBar();
        }

        private void CancelProcessing()
        {
            if (isProcessing && cancellationTokenSource != null && !cancellationTokenSource.IsCancellationRequested)
            {
                cancellationTokenSource.Cancel();
                processStatus = "Cancelling...";
            }
        }

        // ---------------------------------------------------------
        // UI LAYOUT & STYLE HELPERS
        // ---------------------------------------------------------

        private void InitializeStyles()
        {
            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 13,
                    margin = new RectOffset(0, 0, 5, 5)
                };
            }
            headerStyle.normal.textColor = EditorGUIUtility.isProSkin ? new Color(0.85f, 0.85f, 0.85f) : new Color(0.2f, 0.2f, 0.2f);

            if (panelStyle == null)
            {
                panelStyle = new GUIStyle(EditorStyles.helpBox)
                {
                    padding = new RectOffset(10, 10, 10, 10),
                    margin = new RectOffset(5, 5, 5, 5)
                };
            }
        }

        private void BeginPanel(string title)
        {
            EditorGUILayout.BeginVertical(panelStyle);
            EditorGUILayout.LabelField(title, headerStyle);

            Rect rect = EditorGUILayout.GetControlRect(false, 1);
            rect.height = 1;
            EditorGUI.DrawRect(rect, EditorGUIUtility.isProSkin ? new Color(0.3f, 0.3f, 0.3f, 1f) : new Color(0.7f, 0.7f, 0.7f, 1f));

            EditorGUILayout.Space(5);
        }

        private void EndPanel()
        {
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(5);
        }

        private int DrawResolutionPopup(string label, string tooltip, int currentValue, int[] options, string[] labels)
        {
            int index = Array.IndexOf(options, currentValue);
            if (index == -1) index = options.Length > 4 ? 4 : 0;
            return options[EditorGUILayout.Popup(new GUIContent(label, tooltip), index, labels)];
        }

        // ---------------------------------------------------------
        // MAIN GUI LOOP
        // ---------------------------------------------------------

        private void OnGUI()
        {
            InitializeStyles();
            EditorGUILayout.Space();

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            EditorGUI.BeginDisabledGroup(isProcessing);

            DrawMergerUI();
            DrawOutputFolderUI();

            EditorGUI.EndDisabledGroup();
            EditorGUILayout.Space(5);
            EditorGUILayout.EndScrollView();

            DrawFooter();
            DrawPromotionalBillboard();
        }

        private void DrawMergerUI()
        {
            BeginPanel("1. Source Terrains");
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent("Add Selected (Hierarchy)", "Add currently selected Terrains from the Scene Hierarchy.")))
            {
                var selection = Selection.gameObjects;
                if (selection.Length == 0)
                {
                    // Fallback Auto-Gather Magic
                    if (EditorUtility.DisplayDialog("No Terrains Selected",
                        "You currently have no objects selected in the Hierarchy.\n\nWould you like to automatically find and add ALL active terrains in the current Scene?",
                        "Yes, Auto-Gather", "Cancel"))
                    {
#if UNITY_2023_1_OR_NEWER
                        var allTerrains = UnityEngine.Object.FindObjectsByType<Terrain>(UnityEngine.FindObjectsSortMode.None);
#else
                        var allTerrains = UnityEngine.Object.FindObjectsOfType<Terrain>();
#endif
                        int added = 0;
                        foreach (var t in allTerrains)
                        {
                            if (t != null && t.gameObject.activeInHierarchy && !sourceTerrains.Contains(t))
                            {
                                sourceTerrains.Add(t);
                                added++;
                            }
                        }
                        if (added > 0)
                        {
                            CalculateMergerBounds();
                            SceneView.RepaintAll();
                        }
                        else
                        {
                            EditorUtility.DisplayDialog("Notice", "No active terrains found in the Scene.", "OK");
                        }
                    }
                }
                else
                {
                    foreach (var go in selection)
                    {
                        var terrains = go.GetComponentsInChildren<Terrain>();
                        foreach (var t in terrains)
                        {
                            if (t != null && !sourceTerrains.Contains(t)) sourceTerrains.Add(t);
                        }
                    }
                    CalculateMergerBounds();
                    SceneView.RepaintAll();
                }
            }
            if (GUILayout.Button(new GUIContent("Clear List", "Remove all terrains from the current merge queue."), GUILayout.Width(80)))
            {
                sourceTerrains.Clear();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(3);

            EditorGUILayout.BeginVertical(EditorStyles.textArea);
            if (sourceTerrains.Count == 0)
            {
                EditorGUILayout.LabelField("No terrains added to merge list.", EditorStyles.centeredGreyMiniLabel);
            }
            else
            {
                for (int i = 0; i < sourceTerrains.Count; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    sourceTerrains[i] = (Terrain)EditorGUILayout.ObjectField(sourceTerrains[i], typeof(Terrain), true);

                    if (GUILayout.Button(new GUIContent("X", "Remove this terrain"), EditorStyles.miniButtonRight, GUILayout.Width(25)))
                    {
                        sourceTerrains.RemoveAt(i);
                        i--;
                        CalculateMergerBounds();
                        SceneView.RepaintAll();
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }
            EditorGUILayout.EndVertical();
            EndPanel();

            BeginPanel("2. Merger Bounds");
            if (GUILayout.Button(new GUIContent("Auto-Calculate Bounds from Sources", "Computes the minimal bounding box encompassing all source terrains.")))
            {
                CalculateMergerBounds();
                SceneView.RepaintAll();
            }

            EditorGUILayout.Space(3);

            EditorGUI.BeginChangeCheck();
            MergerBounds mb = configuration.Bounds;
            EditorGUILayout.BeginHorizontal();
            mb.XMin = EditorGUILayout.FloatField(new GUIContent("X Min", "Minimum world X coordinate."), mb.XMin);
            mb.XMax = EditorGUILayout.FloatField(new GUIContent("X Max", "Maximum world X coordinate."), mb.XMax);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            mb.ZMin = EditorGUILayout.FloatField(new GUIContent("Z Min", "Minimum world Z coordinate."), mb.ZMin);
            mb.ZMax = EditorGUILayout.FloatField(new GUIContent("Z Max", "Maximum world Z coordinate."), mb.ZMax);
            EditorGUILayout.EndHorizontal();

            if (EditorGUI.EndChangeCheck())
            {
                configuration.Bounds = mb;
                SceneView.RepaintAll();
            }
            EndPanel();

            BeginPanel("3. Operation Settings");
            configuration.TargetTerrainName = EditorGUILayout.TextField(new GUIContent("Target Name", "Name of the newly merged master terrain GameObject and generated asset."), configuration.TargetTerrainName);
            configuration.TargetBasemapResolution = DrawResolutionPopup("Basemap Res (PwrOf2)", "Resolution for the merged composite basemap.", configuration.TargetBasemapResolution, StandardResOptions, StandardResLabels);

            EditorGUILayout.Space(2);
            configuration.BlendRadius = EditorGUILayout.Slider(new GUIContent("Blend Radius (m)", "Radius in meters to feather overlapping terrain edges. Higher values create smoother transitions where grids are uneven."), configuration.BlendRadius, 0f, 500f);

            if (configuration.BlendRadius > 0f)
            {
                if (configuration.BlendRadius > 50f)
                {
                    EditorGUILayout.HelpBox("A very large blend radius may cause a noticeable loss of sharp geographical features where terrains overlap.", MessageType.Warning);
                }
                else
                {
                    EditorGUILayout.HelpBox("Blend Radius softly interpolates heights and splatmaps between overlapping terrains to prevent hard seams. This may increase processing time.", MessageType.Info);
                }
            }

            EditorGUILayout.Space(2);
            configuration.CopySettingsFromFirstTerrain = EditorGUILayout.Toggle(new GUIContent("Copy Source Settings", "Inherit material and rendering settings from the first source terrain in the list."), configuration.CopySettingsFromFirstTerrain);
            disableSourceAfterMerge = EditorGUILayout.Toggle(new GUIContent("Disable Sources After Merge", "Automatically deactivate all original source terrains once the merge completes."), disableSourceAfterMerge);
            EndPanel();
        }

        private void CalculateMergerBounds()
        {
            sourceTerrains.RemoveAll(t => t == null);
            if (sourceTerrains.Count == 0) return;

            float minX = float.MaxValue, minZ = float.MaxValue;
            float maxX = float.MinValue, maxZ = float.MinValue;

            foreach (var t in sourceTerrains)
            {
                if (t.terrainData == null) continue;
                Vector3 pos = t.transform.position;
                Vector3 size = t.terrainData.size;

                if (pos.x < minX) minX = pos.x;
                if (pos.z < minZ) minZ = pos.z;
                if (pos.x + size.x > maxX) maxX = pos.x + size.x;
                if (pos.z + size.z > maxZ) maxZ = pos.z + size.z;
            }

            if (minX <= maxX && minZ <= maxZ)
            {
                configuration.Bounds = new MergerBounds(minX, maxX, minZ, maxZ);
            }
        }

        private void DrawOutputFolderUI()
        {
            BeginPanel("Global Output Configuration");
            useSmartPathing = EditorGUILayout.Toggle(
                new GUIContent("Smart Auto-Pathing", "Dynamically generates an output folder directly next to the Source Terrain's original asset file."),
                useSmartPathing);

            EditorGUILayout.Space(2);

            if (useSmartPathing)
            {
                GUI.enabled = false;
                EditorGUILayout.TextField(new GUIContent("Output Path", "Preview of the dynamically resolved directory."), GetSmartOutputFolder());
                GUI.enabled = true;
                EditorGUILayout.HelpBox("Assets will be safely organized into an auto-created timestamped subfolder relative to your primary Source Terrain's project directory.", MessageType.Info);
            }
            else
            {
                EditorGUILayout.BeginHorizontal();
                customOutputFolder = EditorGUILayout.TextField(new GUIContent("Custom Path", "Project-relative path (e.g. Assets/TerrainData/)."), customOutputFolder);
                if (GUILayout.Button("Browse", GUILayout.Width(70)))
                {
                    string path = EditorUtility.OpenFolderPanel("Select Save Folder", "Assets", "");
                    if (!string.IsNullOrEmpty(path))
                    {
                        if (path.StartsWith(Application.dataPath))
                        {
                            customOutputFolder = "Assets" + path.Substring(Application.dataPath.Length);
                            if (!customOutputFolder.EndsWith("/")) customOutputFolder += "/";
                            GUI.FocusControl(null);
                        }
                        else
                        {
                            EditorUtility.DisplayDialog("Invalid Folder", "Please select a folder within the project's Assets directory.", "OK");
                        }
                    }
                }
                EditorGUILayout.EndHorizontal();
            }
            EndPanel();
        }

        private string GetSmartOutputFolder()
        {
            string sourceAssetPath = null;

            if (sourceTerrains.Count > 0)
            {
                foreach (var t in sourceTerrains)
                {
                    if (t != null && t.terrainData != null)
                    {
                        string path = AssetDatabase.GetAssetPath(t.terrainData);
                        if (!string.IsNullOrEmpty(path))
                        {
                            sourceAssetPath = path;
                            break;
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(sourceAssetPath) && sourceAssetPath.StartsWith("Assets"))
            {
                string dir = Path.GetDirectoryName(sourceAssetPath);
                return Path.Combine(dir, "Merged_Terrains").Replace("\\", "/");
            }

            return "Assets/TerrainData";
        }

        private void DrawFooter()
        {
            EditorGUILayout.Space();
            bool isPro = EditorGUIUtility.isProSkin;

            if (!isProcessing)
            {
                GUI.backgroundColor = isPro ? new Color(0.25f, 0.65f, 0.35f) : new Color(0.4f, 0.85f, 0.5f);
                GUIStyle executeBtnStyle = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold, fontSize = 13 };

                if (GUILayout.Button("Execute Terrain Merge", executeBtnStyle, GUILayout.Height(40)))
                {
                    InitiateMerging();
                }
                GUI.backgroundColor = Color.white;

                // Safe Custom Revert Button (Survives Scripts Reloading natively)
                if (lastMergeRevertData != null && !string.IsNullOrEmpty(lastMergeRevertData.MergedGameObjectGlobalId))
                {
                    EditorGUILayout.Space();
                    GUI.backgroundColor = isPro ? new Color(0.85f, 0.45f, 0.15f) : new Color(0.95f, 0.55f, 0.25f);

                    if (GUILayout.Button(new GUIContent("Revert Last Merge", "Undo the previous merge operation. This will delete the newly generated assets and re-enable the original Source Terrains."), GUILayout.Height(30)))
                    {
                        if (EditorUtility.DisplayDialog("Revert Merge", "Are you sure you want to revert the last merge? This will permanently delete the generated master terrain asset from the project.", "Yes, Revert", "Cancel"))
                        {
                            RevertLastMerge();
                        }
                    }
                    GUI.backgroundColor = Color.white;
                }
            }
            else
            {
                GUI.backgroundColor = isPro ? new Color(0.8f, 0.3f, 0.3f) : new Color(1f, 0.4f, 0.4f);
                GUIStyle cancelBtnStyle = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold, fontSize = 13 };

                if (GUILayout.Button("Cancel Processing", cancelBtnStyle, GUILayout.Height(40)))
                {
                    CancelProcessing();
                }
                GUI.backgroundColor = Color.white;
            }

            EditorGUILayout.Space();

            if (isProcessing)
            {
                Rect r = EditorGUILayout.BeginVertical();
                EditorGUI.ProgressBar(r, currentProgress, processStatus);
                GUILayout.Space(22);
                EditorGUILayout.EndVertical();
            }
        }

        private void DrawPromotionalBillboard()
        {
            GUILayout.Space(5);
            bool isPro = EditorGUIUtility.isProSkin;

            Color oldBg = GUI.backgroundColor;
            GUI.backgroundColor = isPro ? new Color(0.25f, 0.3f, 0.4f, 1f) : new Color(0.85f, 0.9f, 0.95f, 1f);
            EditorGUILayout.BeginVertical(panelStyle);
            GUI.backgroundColor = oldBg;

            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            titleStyle.normal.textColor = isPro ? new Color(1f, 0.8f, 0.6f) : new Color(0.6f, 0.3f, 0.1f);

            GUIStyle descStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontSize = 11
            };
            descStyle.normal.textColor = isPro ? new Color(0.8f, 0.8f, 0.8f) : new Color(0.2f, 0.2f, 0.2f);

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Expand Your Toolkit", titleStyle);
            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Need to easily divide huge landscapes into optimized, streamable chunks? Check out the Terrain Slicer, the perfect companion tool for slicing your newly merged maps!", descStyle);
            EditorGUILayout.Space(5);

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            Color oldColor = GUI.backgroundColor;
            GUI.backgroundColor = isPro ? new Color(0.9f, 0.5f, 0.2f) : new Color(1f, 0.6f, 0.3f);

            if (GUILayout.Button("Get the Terrain Slicer (FREE)", new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold, fontSize = 12 }, GUILayout.Height(30), GUILayout.Width(250)))
            {
                // Safely links to your publisher page where the Slicer will be visible!
                Application.OpenURL("https://assetstore.unity.com/publishers/120204");
            }
            GUI.backgroundColor = oldColor;

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(2);
            EditorGUILayout.EndVertical();
        }

        // ---------------------------------------------------------
        // ENGINE EXECUTION HOOKS
        // ---------------------------------------------------------

        private void OnProcessingProgress(float progress)
        {
            if (this == null) return;
            currentProgress = progress;

            if (EditorApplication.timeSinceStartup - lastProgressUpdateTime > 0.05)
            {
                lastProgressUpdateTime = EditorApplication.timeSinceStartup;

                if (EditorUtility.DisplayCancelableProgressBar("Merging Terrains...", processStatus, progress))
                {
                    CancelProcessing();
                }
            }
            Repaint();
        }

        private void InitiateMerging()
        {
            sourceTerrains.RemoveAll(t => t == null);

            if (sourceTerrains.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "At least one source terrain is required to merge.", "OK");
                return;
            }

            if (configuration.Bounds.Width <= 0 || configuration.Bounds.Length <= 0)
            {
                EditorUtility.DisplayDialog("Error", "Merger bounds must have a positive width and length.", "OK");
                return;
            }

            double totalArea = (double)configuration.Bounds.Width * (double)configuration.Bounds.Length;
            if (sourceTerrains.Count > 10 || totalArea > 50000000.0)
            {
                bool proceed = EditorUtility.DisplayDialog(
                    "Massive Merge Warning",
                    $"You are attempting to merge {sourceTerrains.Count} terrains with a bounding area of {totalArea / 1000000.0:F2} square kilometers.\n\n" +
                    "Operations of this magnitude may require significant Editor RAM and processing time. Do you wish to proceed?",
                    "Proceed", "Cancel");
                if (!proceed) return;
            }

            string targetBaseFolder = useSmartPathing ? GetSmartOutputFolder() : customOutputFolder;
            if (string.IsNullOrEmpty(targetBaseFolder)) targetBaseFolder = "Assets/TerrainData";

            targetBaseFolder = targetBaseFolder.TrimEnd('/');
            string projectPath = Application.dataPath.Substring(0, Application.dataPath.Length - 6);
            string baseDirectory = projectPath + targetBaseFolder;
            if (!Directory.Exists(baseDirectory))
            {
                Directory.CreateDirectory(baseDirectory);
                AssetDatabase.Refresh();
            }

            string baseName = string.IsNullOrWhiteSpace(configuration.TargetTerrainName) ? "Merged_Master_Terrain" : configuration.TargetTerrainName;
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string operationFolderRelativePath = $"{targetBaseFolder}/{baseName}_{timestamp}";

            Directory.CreateDirectory(projectPath + operationFolderRelativePath);
            AssetDatabase.Refresh();

            isProcessing = true;
            processStatus = "Starting Merger...";
            currentProgress = 0f;

            cancellationTokenSource?.Dispose();
            cancellationTokenSource = new CancellationTokenSource();

            // Architectural Upgrade: Discard operator successfully absorbs the Task execution 
            // natively, silencing IDE warnings while maintaining callback-driven event bubbling.
            _ = TerrainMergerEngine.MergeTerrainsAsync(
                sourceTerrains,
                configuration,
                (result) => OnMergingComplete(result, operationFolderRelativePath),
                (progress) => {
                    processStatus = $"Processing Merger Data... ({progress * 100:F1}%)";
                    OnProcessingProgress(progress);
                },
                cancellationTokenSource.Token
            );
        }

        private void OnMergingComplete(MergerResult result, string operationFolder)
        {
            if (this == null) return; // Guard against Window termination during payload processing

            isProcessing = false;
            currentProgress = 1.0f;
            EditorUtility.ClearProgressBar();

            cancellationTokenSource?.Dispose();
            cancellationTokenSource = null;

            if (result.Success)
            {
                EditorUtility.DisplayProgressBar("Merging Terrains", "Saving Asset & Setting Up Revert Layer...", 1.0f);
                SaveMergerAssets(result, operationFolder);
                EditorUtility.ClearProgressBar();

                processStatus = "Ready.";
                currentProgress = 0f;
                EditorUtility.DisplayDialog("Success", $"Terrain merging completed successfully.\nTime: {result.ExecutionTime.TotalSeconds:F2}s.\nAsset saved to: {operationFolder}", "OK");
            }
            else
            {
                processStatus = "Ready.";
                currentProgress = 0f;

                if (!result.ErrorMessage.Contains("cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    EditorUtility.DisplayDialog("Merging Failed", result.ErrorMessage, "OK");
                }
            }
        }

        private void SaveMergerAssets(MergerResult result, string folder)
        {
            if (!folder.EndsWith("/")) folder += "/";
            AssetDatabase.StartAssetEditing();

            lastMergeRevertData = new MergeRevertData();

            try
            {
                string assetName = $"{result.MergedTerrain.name}_Data.asset";
                string fullPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, assetName).Replace("\\", "/"));

                // 1. ASSET-FIRST BINDING: Establish the physical asset file on disk first
                AssetDatabase.CreateAsset(result.MergedTerrainData, fullPath);
                lastMergeRevertData.GeneratedAssetPaths.Add(folder.TrimEnd('/'));

                // 2. UNPACK & GLUE: Unpack the payload, inject it, and explicitly bind the orphan textures
                if (result.GeneratedAlphamaps != null)
                {
                    result.MergedTerrainData.SetAlphamaps(0, 0, result.GeneratedAlphamaps);
                    result.MergedTerrainData.SetBaseMapDirty();

                    if (result.MergedTerrain != null)
                    {
                        result.MergedTerrain.Flush();
                    }

                    // Force Unity to save the generated splatmap textures as nested sub-assets
                    if (result.MergedTerrainData.alphamapTextures != null)
                    {
                        for (int i = 0; i < result.MergedTerrainData.alphamapTextures.Length; i++)
                        {
                            Texture2D alphaTex = result.MergedTerrainData.alphamapTextures[i];
                            if (alphaTex != null)
                            {
                                if (!AssetDatabase.Contains(alphaTex))
                                {
                                    alphaTex.name = "SplatAlpha " + i;
                                    AssetDatabase.AddObjectToAsset(alphaTex, result.MergedTerrainData);
                                }
                                EditorUtility.SetDirty(alphaTex);
                            }
                        }
                    }
                    EditorUtility.SetDirty(result.MergedTerrainData);
                }

                GlobalObjectId mergedId = GlobalObjectId.GetGlobalObjectIdSlow(result.MergedTerrain.gameObject);
                lastMergeRevertData.MergedGameObjectGlobalId = mergedId.ToString();

                if (disableSourceAfterMerge)
                {
                    foreach (var t in sourceTerrains)
                    {
                        if (t != null)
                        {
                            GlobalObjectId srcId = GlobalObjectId.GetGlobalObjectIdSlow(t.gameObject);
                            lastMergeRevertData.DisabledTerrainGlobalIds.Add(srcId.ToString());

                            Undo.RecordObject(t.gameObject, "Disable Source Terrain");
                            t.gameObject.SetActive(false);
                        }
                    }
                }

                SessionState.SetString(SessionStateRevertKey, JsonUtility.ToJson(lastMergeRevertData));
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save merged terrain asset: {ex.Message}");
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                UnityEngine.Object folderObj = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder.TrimEnd('/'));
                if (folderObj != null)
                {
                    EditorGUIUtility.PingObject(folderObj);
                }
                else if (result.MergedTerrain != null)
                {
                    EditorGUIUtility.PingObject(result.MergedTerrain.gameObject);
                }

                if (result.MergedTerrain != null) Selection.activeGameObject = result.MergedTerrain.gameObject;
            }
        }

        private void RevertLastMerge()
        {
            if (lastMergeRevertData == null) return;

            if (GlobalObjectId.TryParse(lastMergeRevertData.MergedGameObjectGlobalId, out GlobalObjectId mergedId))
            {
                GameObject targetGO = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(mergedId) as GameObject;
                if (targetGO != null) DestroyImmediate(targetGO); // GameObjects are safely destroyed from Editor scenes natively
            }

            foreach (var idStr in lastMergeRevertData.DisabledTerrainGlobalIds)
            {
                if (GlobalObjectId.TryParse(idStr, out GlobalObjectId srcId))
                {
                    GameObject sourceGO = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(srcId) as GameObject;
                    if (sourceGO != null) sourceGO.SetActive(true);
                }
            }

            foreach (var path in lastMergeRevertData.GeneratedAssetPaths)
            {
                if (!string.IsNullOrEmpty(path))
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }

            lastMergeRevertData = null;
            SessionState.EraseString(SessionStateRevertKey);

            SceneView.RepaintAll();
            EditorUtility.DisplayDialog("Revert Complete", "The last merge operation has been fully reverted.", "OK");
        }

        // ---------------------------------------------------------
        // SCENE GUI DRAWING
        // ---------------------------------------------------------

        private void OnSceneGUI(SceneView sceneView)
        {
            if (isProcessing) return;
            if (configuration.Bounds.Width <= 0 || configuration.Bounds.Length <= 0) return;

            Handles.color = new Color(1.0f, 0.6f, 0.2f, 0.8f);

            float minY = 0f;
            float maxY = 100f;

            if (sourceTerrains.Count > 0)
            {
                minY = float.MaxValue;
                maxY = float.MinValue;
                foreach (var t in sourceTerrains)
                {
                    if (t == null || t.terrainData == null) continue;
                    minY = Mathf.Min(minY, t.transform.position.y);
                    maxY = Mathf.Max(maxY, t.transform.position.y + t.terrainData.size.y);
                }
                if (minY == float.MaxValue) { minY = 0f; maxY = 100f; }
            }

            Vector3 center = new Vector3(
                configuration.Bounds.XMin + configuration.Bounds.Width * 0.5f,
                minY + (maxY - minY) * 0.5f,
                configuration.Bounds.ZMin + configuration.Bounds.Length * 0.5f
            );
            Vector3 size = new Vector3(configuration.Bounds.Width, maxY - minY, configuration.Bounds.Length);

            Handles.DrawWireCube(center, size);

            Handles.color = new Color(0.8f, 0.8f, 0.8f, 0.3f);
            foreach (var t in sourceTerrains)
            {
                if (t != null && t.terrainData != null)
                {
                    Vector3 tSize = t.terrainData.size;
                    Vector3 tCenter = t.transform.position + new Vector3(tSize.x * 0.5f, tSize.y * 0.5f, tSize.z * 0.5f);
                    Handles.DrawWireCube(tCenter, tSize);
                }
            }
        }
    }
}