using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared material factory — every material is generated in code from URP Lit
/// (no downloaded assets). Results are cached by colour so mobile draw-call
/// batching can still merge same-coloured objects.
/// </summary>
public static class MaterialLib
{
    static Shader _lit;
    static readonly Dictionary<int, Material> _cache = new Dictionary<int, Material>();

    static Shader Lit
    {
        get
        {
            if (_lit == null)
                _lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return _lit;
        }
    }

    public static Material Get(Color color, float metallic = 0f, float smoothness = 0.4f)
    {
        int key = color.GetHashCode() ^ (int)(metallic * 100f) ^ ((int)(smoothness * 1000f) << 8);
        Material mat;
        if (!_cache.TryGetValue(key, out mat))
        {
            mat = new Material(Lit);
            mat.color = color;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Glossiness", smoothness); // built-in Standard fallback
            _cache[key] = mat;
        }
        return mat;
    }
}
