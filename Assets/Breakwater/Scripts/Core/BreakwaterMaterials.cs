using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Safe runtime material factory that guarantees opaque, depth-buffered lit 3D materials
/// (never falling back to transparent Sprites/Default which causes Z-sorting / invisible boat bugs).
/// </summary>
public static class BreakwaterMaterials
{
    private static Material cachedBase;
    private static Material cachedPrimitiveFallback;

    public static Material CreateLitMaterial(Color color, float smoothness = 0.35f, float metallic = 0.05f)
    {
        Material mat = InstantiateBaseOpaqueMaterial();
        SetMaterialColor(mat, color);

        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

        return mat;
    }

    public static Material CreateWaterMaterial(Color color)
    {
        var theme = BreakwaterAssetTheme.Load();
        if (theme != null && theme.customWaterMaterial != null)
        {
            var custom = new Material(theme.customWaterMaterial);
            SetMaterialColor(custom, color);
            return custom;
        }

        return CreateLitMaterial(color, smoothness: 0.72f, metallic: 0.08f);
    }

    private static Material InstantiateBaseOpaqueMaterial()
    {
        if (cachedBase == null)
        {
            var loaded = Resources.Load<Material>("Materials/BreakwaterBaseMat");
            // Only accept the cached base material if its shader is opaque (not Sprites/Default or UI/Default)
            if (loaded != null && loaded.shader != null &&
                !loaded.shader.name.Contains("Sprites") &&
                !loaded.shader.name.Contains("UI/"))
            {
                cachedBase = loaded;
            }
        }

        if (cachedBase != null)
        {
            return new Material(cachedBase);
        }

        bool isSrp = GraphicsSettings.currentRenderPipeline != null;
        Shader s = isSrp
            ? (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"))
            : (Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Mobile/Diffuse"));

        if (s != null)
        {
            return new Material(s);
        }

        // Ultimate fallback: clone Unity's built-in opaque primitive material (always depth-buffered)
        if (cachedPrimitiveFallback == null)
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cachedPrimitiveFallback = new Material(temp.GetComponent<Renderer>().sharedMaterial);
            Object.Destroy(temp);
        }
        return new Material(cachedPrimitiveFallback);
    }

    private static void SetMaterialColor(Material mat, Color color)
    {
        if (mat == null) return;
        color.a = 1f;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        mat.color = color;
    }
}
