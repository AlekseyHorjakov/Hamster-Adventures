using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Материалы воды на шейдере Hamster/VFX/WaterSoftEdge: мягкий край вместо прямоугольной «рамки».
/// Меню: Tools → Хомяк → Вода: материалы.
/// Создаёт/обновляет только материалы в Assets/VFX/Materials. Сцену и спрайты не трогает.
/// </summary>
public static class WaterMaterialBuilder
{
    private const string ShaderName = "Hamster/VFX/WaterSoftEdge";
    private const string MaterialFolder = "Assets/VFX/Materials";

    private sealed class Preset
    {
        public string Name;
        public Color Tint;
        public float Alpha;
        public float FadeX;
        public float FadeY;
        public float Pulse;
    }

    private static readonly Preset[] Presets =
    {
        // Большая гладь озера: края гасим сильно, чтобы спрайт не читался полосой.
        new Preset { Name = "Water_LakeSurface", Tint = new Color(0.35f, 0.62f, 0.78f), Alpha = 0.90f, FadeX = 0.16f, FadeY = 0.40f, Pulse = 0.03f },

        // Глубокая вода под гладью: чуть темнее, мягче по краям.
        new Preset { Name = "Water_DeepBody", Tint = new Color(0.16f, 0.37f, 0.55f), Alpha = 0.95f, FadeX = 0.22f, FadeY = 0.22f, Pulse = 0.02f },

        // Заплатки-лужи на земле: узкая мягкая кромка, чтобы не резать глаз.
        new Preset { Name = "Water_PatchSoft", Tint = new Color(0.45f, 0.72f, 0.85f), Alpha = 0.55f, FadeX = 0.18f, FadeY = 0.18f, Pulse = 0.04f },

        // Кромка берега и водопады: только по вертикали, чтобы не было «обрезанной» воды.
        new Preset { Name = "Water_FallEdge", Tint = new Color(0.75f, 0.88f, 0.95f), Alpha = 0.80f, FadeX = 0.10f, FadeY = 0.30f, Pulse = 0.06f }
    };

    [MenuItem("Tools/Хомяк/Вода: материалы")]
    public static void BuildAll()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError("[WaterMaterials] Шейдер не найден: " + ShaderName +
                           ". Проверь Assets/VFX/Shaders/WaterSoftEdge.shader и ошибки компиляции шейдера.");
            return;
        }

        EnsureFolder(MaterialFolder);

        foreach (Preset preset in Presets)
        {
            BuildMaterial(shader, preset);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[WaterMaterials] Готово: " + Presets.Length + " материала в " + MaterialFolder);
    }

    private static void BuildMaterial(Shader shader, Preset preset)
    {
        string path = MaterialFolder + "/" + preset.Name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetColor("_Color", preset.Tint);
        material.SetFloat("_Alpha", preset.Alpha);
        material.SetFloat("_FadeX", preset.FadeX);
        material.SetFloat("_FadeY", preset.FadeY);
        material.SetFloat("_NoiseStrength", preset.Pulse);

        EditorUtility.SetDirty(material);
        Debug.Log("[WaterMaterials] " + path + " (alpha " + preset.Alpha.ToString("F2") +
                  ", fadeX " + preset.FadeX.ToString("F2") + ", fadeY " + preset.FadeY.ToString("F2") + ")");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = Path.GetFileName(path);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, leaf);
    }
}
