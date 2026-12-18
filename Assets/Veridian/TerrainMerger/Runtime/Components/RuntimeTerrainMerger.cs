using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Veridian.Perspective.TerrainMerger.Core;

namespace Veridian.Perspective.TerrainMerger.Components
{
    // The MovedFrom Attribute safely upgrades existing serialized instances if developers migrate to this commercial build!
    [MovedFrom(true, "Veridian.SlicerAndSplicer.TerrainMerger.Components", "Assembly-CSharp", "RuntimeTerrainMerger")]
    [AddComponentMenu("Veridian/Terrain Merger/Runtime Terrain Merger")]
    public class RuntimeTerrainMerger : MonoBehaviour
    {
        [Header("Source Configuration")]
        [Tooltip("The list of terrains to merge. Assign manually or populate dynamically via GatherTerrainsInBounds().")]
        public List<Terrain> sourceTerrains = new List<Terrain>();

        [Header("Merger Parameters")]
        public MergerConfiguration configuration = MergerConfiguration.Default(new MergerBounds(0, 1000, 0, 1000));

        [Tooltip("If true, bounds will be auto-calculated to encompass all source terrains dynamically.")]
        public bool autoCalculateBounds = true;

        [Header("Runtime Options")]
        [Tooltip("Start the merge automatically when the component starts.")]
        public bool mergeOnStart = false;

        [Tooltip("Disable original source terrains once the merge completes successfully.")]
        public bool disableSourcesAfterMerge = true;

        private float _currentProgress = 0f;
        private bool _isMerging = false;
        private CancellationTokenSource _cts;

        private Terrain _mergedTerrain;
        private TerrainData _mergedTerrainData;
        private List<GameObject> _disabledSources = new List<GameObject>();

        public event Action<MergerResult> OnMergeCompleted;
        public event Action<float> OnProgressUpdated;

        public bool IsMerging => _isMerging;
        public float CurrentProgress => _currentProgress;
        public Terrain MergedTerrain => _mergedTerrain;

        private void Start()
        {
            if (mergeOnStart)
            {
                StartMerging();
            }
        }

        private void OnDestroy()
        {
            CancelMerging();
            DestroyMergedTerrain(); // Flush transient RAM immediately
        }

        public void GatherTerrainsInBounds(Bounds bounds)
        {
            sourceTerrains.Clear();
            if (Terrain.activeTerrains == null) return;

            foreach (Terrain t in Terrain.activeTerrains)
            {
                if (t == null || t.terrainData == null || t == _mergedTerrain) continue;

                Vector3 center = t.transform.position + t.terrainData.size * 0.5f;
                Bounds tBounds = new Bounds(center, t.terrainData.size);

                if (bounds.Intersects(tBounds))
                {
                    sourceTerrains.Add(t);
                }
            }

            if (autoCalculateBounds)
            {
                CalculateBoundsFromSources();
            }
        }

        public void CalculateBoundsFromSources()
        {
            sourceTerrains.RemoveAll(t => t == null || t.terrainData == null);
            if (sourceTerrains.Count == 0) return;

            float minX = float.MaxValue, minZ = float.MaxValue;
            float maxX = float.MinValue, maxZ = float.MinValue;

            foreach (var t in sourceTerrains)
            {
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

        public void StartMerging()
        {
            if (_isMerging || TerrainMergerEngine.IsProcessing)
            {
                Debug.LogWarning("Terrain merging is already in progress.");
                return;
            }

            sourceTerrains.RemoveAll(t => t == null);

            if (sourceTerrains.Count == 0)
            {
                Debug.LogError("No source terrains assigned for merging.");
                return;
            }

            if (autoCalculateBounds)
            {
                CalculateBoundsFromSources();
            }

            if (configuration.Bounds.Width <= 0 || configuration.Bounds.Length <= 0)
            {
                Debug.LogError("Merger bounds must have a positive width and length.");
                return;
            }

            DestroyMergedTerrain();

            _isMerging = true;
            _currentProgress = 0f;

            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            // Safely execute asynchronous task without compiler warnings
            _ = TerrainMergerEngine.MergeTerrainsAsync(
                sourceTerrains,
                configuration,
                OnMergeCompleteCallback,
                OnProgressCallback,
                _cts.Token
            );
        }

        public void CancelMerging()
        {
            if (_isMerging && _cts != null && !_cts.IsCancellationRequested)
            {
                _cts.Cancel();
            }
        }

        public void DestroyMergedTerrain()
        {
            if (_mergedTerrain != null)
            {
                if (Application.isPlaying) Destroy(_mergedTerrain.gameObject);
                else DestroyImmediate(_mergedTerrain.gameObject);
                _mergedTerrain = null;
            }

            if (_mergedTerrainData != null)
            {
                // Architecture Fix: Prevented highly destructive 'allowDestroyingAssets' wipe. 
                // Only clears transient runtime RAM now.
                if (Application.isPlaying) Destroy(_mergedTerrainData);
                else DestroyImmediate(_mergedTerrainData);
                _mergedTerrainData = null;
            }

            foreach (var go in _disabledSources)
            {
                if (go != null) go.SetActive(true);
            }
            _disabledSources.Clear();
        }

        private void OnProgressCallback(float progress)
        {
            if (this == null) return;
            _currentProgress = progress;
            OnProgressUpdated?.Invoke(progress);
        }

        private void OnMergeCompleteCallback(MergerResult result)
        {
            if (this == null) return;

            _isMerging = false;
            _currentProgress = 1f;

            _cts?.Dispose();
            _cts = null;

            if (result.Success)
            {
                _mergedTerrain = result.MergedTerrain;
                _mergedTerrainData = result.MergedTerrainData;

                if (_mergedTerrain != null)
                {
                    _mergedTerrain.transform.SetParent(transform, true);
                }

                // Unpack the decoupled alphamap payload and apply it safely in RAM
                if (_mergedTerrainData != null && result.GeneratedAlphamaps != null)
                {
                    _mergedTerrainData.SetAlphamaps(0, 0, result.GeneratedAlphamaps);
                    _mergedTerrainData.SetBaseMapDirty();
                    if (_mergedTerrain != null) _mergedTerrain.Flush();
                }

                if (disableSourcesAfterMerge)
                {
                    foreach (var t in sourceTerrains)
                    {
                        if (t != null && t.gameObject.activeSelf)
                        {
                            _disabledSources.Add(t.gameObject);
                            t.gameObject.SetActive(false);
                        }
                    }
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(result.ErrorMessage) && !result.ErrorMessage.Contains("cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    Debug.LogError($"Runtime terrain merging failed: {result.ErrorMessage}");
                }
            }

            OnMergeCompleted?.Invoke(result);
        }
    }
}