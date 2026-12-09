
using UnityEngine;
using UnityEditor;

public class SoftTerrainPainter : EditorWindow
{
    private Terrain terrain;

    private int selectedLayer = 0;

    private float brushSize = 10f;
    private float opacity = 0.5f;
    private float hardness = 0.2f;

    private bool showBrush = true;
    private bool isPainting = false;

    private Vector3 brushPosition;
    private bool hasBrushPosition = false;

    [MenuItem("Window/Terrain Texture Painter")]
    public static void OpenWindow()
    {
        GetWindow<SoftTerrainPainter>("Terrain Painter");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        isPainting = false;
    }

    private void OnGUI()
    {
        GUILayout.Label(
            "Soft Terrain Texture Painter",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space();

        terrain = (Terrain)EditorGUILayout.ObjectField(
            "Terrain",
            terrain,
            typeof(Terrain),
            true
        );

        if (terrain == null)
        {
            if (GUILayout.Button("Use Selected Terrain"))
            {
                terrain = Selection.activeGameObject != null
                    ? Selection.activeGameObject.GetComponent<Terrain>()
                    : Terrain.activeTerrain;
            }
        }

        if (terrain == null)
        {
            EditorGUILayout.HelpBox(
                "Assign a Terrain to start painting.",
                MessageType.Info
            );
            return;
        }

        TerrainData data = terrain.terrainData;

        if (data == null || data.terrainLayers.Length == 0)
        {
            EditorGUILayout.HelpBox(
                "Your Terrain has no texture layers. Add layers using Paint Texture in the Terrain Inspector.",
                MessageType.Warning
            );
            return;
        }

        EditorGUILayout.Space();

        GUILayout.Label("Texture Selection", EditorStyles.boldLabel);

        string[] layerNames = new string[data.terrainLayers.Length];

        for (int i = 0; i < layerNames.Length; i++)
        {
            layerNames[i] = data.terrainLayers[i] != null
                ? data.terrainLayers[i].name
                : "Missing Layer";
        }

        selectedLayer = Mathf.Clamp(
            selectedLayer,
            0,
            layerNames.Length - 1
        );

        selectedLayer = EditorGUILayout.Popup(
            "Texture",
            selectedLayer,
            layerNames
        );

        EditorGUILayout.Space();

        GUILayout.Label("Brush Settings", EditorStyles.boldLabel);

        brushSize = EditorGUILayout.Slider(
            "Brush Size (meters)",
            brushSize,
            1f,
            100f
        );

        opacity = EditorGUILayout.Slider(
            "Opacity",
            opacity,
            0.01f,
            1f
        );

        hardness = EditorGUILayout.Slider(
            "Hardness",
            hardness,
            0f,
            1f
        );

        showBrush = EditorGUILayout.Toggle(
            "Show Brush Preview",
            showBrush
        );

        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "Move your mouse over the Terrain and hold LEFT MOUSE BUTTON to paint. Use Ctrl+Z to undo.",
            MessageType.Info
        );

        if (GUILayout.Button("Refresh Scene View"))
        {
            SceneView.RepaintAll();
        }
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (terrain == null || terrain.terrainData == null)
            return;

        TerrainCollider terrainCollider =
            terrain.GetComponent<TerrainCollider>();

        if (terrainCollider == null)
            return;

        Event e = Event.current;

        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);

        RaycastHit hit;

        bool hitTerrain = terrainCollider.Raycast(
            ray,
            out hit,
            Mathf.Infinity
        );

        if (hitTerrain)
        {
            brushPosition = hit.point;
            hasBrushPosition = true;
        }
        else
        {
            hasBrushPosition = false;
        }

        int controlID = GUIUtility.GetControlID(
            FocusType.Passive
        );

        if (hitTerrain && showBrush)
        {
            Handles.color = Color.white;

            Handles.DrawWireDisc(
                hit.point + Vector3.up * 0.05f,
                Vector3.up,
                brushSize * 0.5f
            );

            Handles.color = new Color(1f, 1f, 1f, 0.15f);

            Handles.DrawSolidDisc(
                hit.point + Vector3.up * 0.04f,
                Vector3.up,
                brushSize * 0.5f
            );
        }

        if (hitTerrain &&
            e.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(controlID);
        }

        if (hitTerrain &&
            e.type == EventType.MouseDown &&
            e.button == 0 &&
            !e.alt)
        {
            Undo.RegisterCompleteObjectUndo(
                terrain.terrainData,
                "Paint Terrain Texture"
            );

            isPainting = true;

            PaintAtPosition(hit.point);

            e.Use();
        }

        if (isPainting &&
            e.type == EventType.MouseDrag &&
            e.button == 0)
        {
            if (hitTerrain)
            {
                PaintAtPosition(hit.point);
            }

            e.Use();
        }

        if (isPainting &&
            e.type == EventType.MouseUp &&
            e.button == 0)
        {
            isPainting = false;

            e.Use();
        }

        if (hitTerrain || isPainting)
        {
            sceneView.Repaint();
        }
    }

    private void PaintAtPosition(Vector3 worldPosition)
    {
        TerrainData data = terrain.terrainData;

        int width = data.alphamapWidth;
        int height = data.alphamapHeight;

        Vector3 terrainPosition = terrain.transform.position;
        Vector3 terrainSize = data.size;

        float normalizedX =
            (worldPosition.x - terrainPosition.x) / terrainSize.x;

        float normalizedZ =
            (worldPosition.z - terrainPosition.z) / terrainSize.z;

        float centerX = normalizedX * (width - 1);
        float centerY = normalizedZ * (height - 1);

        float pixelsPerMeterX = (width - 1) / terrainSize.x;
        float pixelsPerMeterZ = (height - 1) / terrainSize.z;

        float radius = brushSize * 0.5f;

        int radiusX = Mathf.CeilToInt(radius * pixelsPerMeterX);
        int radiusY = Mathf.CeilToInt(radius * pixelsPerMeterZ);

        int minX = Mathf.Max(0, Mathf.FloorToInt(centerX - radiusX));
        int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(centerX + radiusX));

        int minY = Mathf.Max(0, Mathf.FloorToInt(centerY - radiusY));
        int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(centerY + radiusY));

        int patchWidth = maxX - minX + 1;
        int patchHeight = maxY - minY + 1;

        float[,,] alphamaps = data.GetAlphamaps(
            minX,
            minY,
            patchWidth,
            patchHeight
        );

        int layerCount = data.alphamapLayers;

        float innerRadius = radius * hardness;

        for (int y = 0; y < patchHeight; y++)
        {
            for (int x = 0; x < patchWidth; x++)
            {
                int pixelX = minX + x;
                int pixelY = minY + y;

                float worldX =
                    terrainPosition.x +
                    (pixelX / (float)(width - 1)) * terrainSize.x;

                float worldZ =
                    terrainPosition.z +
                    (pixelY / (float)(height - 1)) * terrainSize.z;

                float distance = Vector2.Distance(
                    new Vector2(worldX, worldZ),
                    new Vector2(worldPosition.x, worldPosition.z)
                );

                if (distance > radius)
                    continue;

                float falloff;

                if (distance <= innerRadius)
                {
                    falloff = 1f;
                }
                else
                {
                    float t = Mathf.InverseLerp(
                        radius,
                        innerRadius,
                        distance
                    );

                    t = Mathf.Clamp01(t);

                    falloff = t * t * (3f - 2f * t);
                }

                float blend = opacity * falloff;

                float oldSelected =
                    alphamaps[y, x, selectedLayer];

                float newSelected =
                    Mathf.Lerp(
                        oldSelected,
                        1f,
                        blend
                    );

                float remaining = 1f - oldSelected;

                if (remaining > 0.00001f)
                {
                    float scale =
                        (1f - newSelected) / remaining;

                    for (int layer = 0; layer < layerCount; layer++)
                    {
                        if (layer == selectedLayer)
                            continue;

                        alphamaps[y, x, layer] *= scale;
                    }
                }
                else
                {
                    for (int layer = 0; layer < layerCount; layer++)
                    {
                        if (layer != selectedLayer)
                            alphamaps[y, x, layer] = 0f;
                    }
                }

                alphamaps[y, x, selectedLayer] = newSelected;
            }
        }

        data.SetAlphamaps(minX, minY, alphamaps);

        EditorUtility.SetDirty(data);

        SceneView.RepaintAll();
    }
}
