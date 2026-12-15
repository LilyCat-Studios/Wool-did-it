using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class AlwaysOnTopCanvas : MonoBehaviour
{
    private static readonly int ZTest = Shader.PropertyToID("unity_GUIZTestMode");
    private readonly Dictionary<Material, Material> _cache = new();

    private void Awake()
    {
        foreach (var g in GetComponentsInChildren<Graphic>(true))
        {
            if (g is TMP_Text tmp && tmp.fontSharedMaterial != null)
                tmp.fontSharedMaterial = GetOverlayMat(tmp.fontSharedMaterial);
                
            else if (g.materialForRendering != null)
                g.material = GetOverlayMat(g.materialForRendering);
        }
    }

    private Material GetOverlayMat(Material orig)
    {
        if (_cache.TryGetValue(orig, out var mat)) return mat;
        mat = new Material(orig);
        mat.SetInt(ZTest, (int)CompareFunction.Always);
        return _cache[orig] = mat;
    }

    private void OnDestroy()
    {
        foreach (var mat in _cache.Values) if (mat) Destroy(mat);
        _cache.Clear();
    }
}
