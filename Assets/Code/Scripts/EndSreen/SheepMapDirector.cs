using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Playables;

[System.Serializable]
public class SheepRoute
{
    public string SheepName;
    public Color RouteColor = Color.white;
    public List<Vector3> WorldNodes = new();
}

public class SheepMapDirector : MonoBehaviour
{
    [Header("Map References")]
    [SerializeField] private Camera _mapCamera;
    [SerializeField] private RectTransform _routeOverlay;
    [SerializeField] private float _textureAspect = 1.0f; // 1.0 for square RenderTexture

    [Header("Prefabs")]
    [SerializeField] private UIMapLineRenderer _linePrefab;
    [SerializeField] private Image _nodeDotPrefab;

    [Header("Director Settings")]
    [SerializeField] private bool _drawSimultaneously = true;
    [SerializeField] private float _secondsPerSegment = 0.25f;
    [SerializeField] private float _delayBetweenSheep = 0.3f;
    [SerializeField] private PlayableDirector _timelineDirector;

    [Header("Routes (Populate via Code or Inspector)")]
    [SerializeField] private List<SheepRoute> _sheepRoutes = new();

    private readonly List<Coroutine> _activeRoutines = new();

    // Public API for your teammate's system to feed in the 6 sheep paths
    public void SetSheepRoutes(List<SheepRoute> newRoutes)
    {
        _sheepRoutes = newRoutes;
    }

    [ContextMenu("Play All Routes")]
    public void PlayAllRoutes()
    {
        if (!gameObject.activeInHierarchy)
        {
            Debug.LogWarning("Cannot play sheep routes while SheepMapDirector is inactive.");
            return;
        }

        StopAllDrawRoutines();
        ClearMap();

        // 1. Freeze the Timeline so it doesn't finish while lines are still drawing
        if (_timelineDirector != null && _timelineDirector.state == PlayState.Playing)
            _timelineDirector.Pause();

        // 2. Start drawing and wait for completion before resuming Timeline
        _activeRoutines.Add(StartCoroutine(PlayAndResumeTimeline()));
    }

    [ContextMenu("Clear Map")]
    public void ClearMap()
    {
        foreach (Transform child in _routeOverlay)
            Destroy(child.gameObject);
    }

    private void StopAllDrawRoutines()
    {
        foreach (Coroutine routine in _activeRoutines)
        {
            if (routine != null)
                StopCoroutine(routine);
        }
        _activeRoutines.Clear();
    }

    private IEnumerator PlayAndResumeTimeline()
    {
        if (_drawSimultaneously)
        {
            List<Coroutine> sheepRoutines = new();
            foreach (SheepRoute route in _sheepRoutes)
            {
                sheepRoutines.Add(StartCoroutine(DrawSingleRoute(route)));
            }

            // Wait until every single sheep finishes its path
            foreach (Coroutine c in sheepRoutines)
            {
                yield return c;
            }
        }
        else
        {
            foreach (SheepRoute route in _sheepRoutes)
            {
                yield return StartCoroutine(DrawSingleRoute(route));
                yield return new WaitForSeconds(_delayBetweenSheep);
            }
        }

        // 3. Unfreeze the Timeline so it plays its final fraction of a second and ends
        if (_timelineDirector != null)
            _timelineDirector.Resume();
    }

    public Vector2 WorldToMapUI(Vector3 worldPos)
    {
        float halfHeight = _mapCamera.orthographicSize;
        float halfWidth = halfHeight * _textureAspect;
        Vector3 camPos = _mapCamera.transform.position;

        float normX = Mathf.InverseLerp(camPos.x - halfWidth, camPos.x + halfWidth, worldPos.x);
        float normY = Mathf.InverseLerp(camPos.z - halfHeight, camPos.z + halfHeight, worldPos.z);

        float uiX = (normX - 0.5f) * _routeOverlay.rect.width;
        float uiY = (normY - 0.5f) * _routeOverlay.rect.height;

        return new Vector2(uiX, uiY);
    }

    private IEnumerator DrawSingleRoute(SheepRoute route)
    {
        if (route.WorldNodes == null || route.WorldNodes.Count == 0)
            yield break;

        UIMapLineRenderer lineRenderer = Instantiate(_linePrefab, _routeOverlay);
        lineRenderer.rectTransform.anchoredPosition = Vector2.zero;
        lineRenderer.rectTransform.sizeDelta = _routeOverlay.rect.size;

        List<Vector2> currentPoints = new();

        // Spawn start node
        Vector2 startUI = WorldToMapUI(route.WorldNodes[0]);
        SpawnNodeDot(startUI, route.RouteColor);
        currentPoints.Add(startUI);

        // Animate segment by segment in node order
        for (int i = 1; i < route.WorldNodes.Count; i++)
        {
            Vector2 prevUI = currentPoints[i - 1];
            Vector2 targetUI = WorldToMapUI(route.WorldNodes[i]);

            currentPoints.Add(prevUI);
            int tipIndex = currentPoints.Count - 1;

            float elapsed = 0f;
            while (elapsed < _secondsPerSegment)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _secondsPerSegment);
                currentPoints[tipIndex] = Vector2.Lerp(prevUI, targetUI, t);
                lineRenderer.SetLineData(currentPoints, route.RouteColor);
                yield return null;
            }

            currentPoints[tipIndex] = targetUI;
            lineRenderer.SetLineData(currentPoints, route.RouteColor);
            SpawnNodeDot(targetUI, route.RouteColor);
        }
    }

    private void SpawnNodeDot(Vector2 uiPos, Color color)
    {
        Image dot = Instantiate(_nodeDotPrefab, _routeOverlay);
        dot.rectTransform.anchoredPosition = uiPos;
        dot.color = color;
    }
}
