using System.IO;
using UnityEditor;
using UnityEngine;

// настройки импорта для наших моделей из Blender (папка Assets/Models)
// чтобы не выставлять руками у каждой fbx
public class ModelImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Models")) return;

        ModelImporter mi = (ModelImporter)assetImporter;
        mi.globalScale = 1f;
        mi.bakeAxisConversion = true; // иначе из блендера модель лежит на боку
        mi.importAnimation = false;   // анимаций в файлах нет

        // дрова и факел - просто предметы, без скелета
        if (assetPath.Contains("Firewood") || assetPath.Contains("Torch"))
        {
            mi.animationType = ModelImporterAnimationType.None;
        }
        else
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }
    }

    // карта нормалей и служебные карты - без sRGB
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Models")) return;

        TextureImporter ti = (TextureImporter)assetImporter;
        if (assetPath.Contains("_Normal")) ti.textureType = TextureImporterType.NormalMap;
        if (assetPath.Contains("_MetallicSmoothness") || assetPath.Contains("_AO")) ti.sRGBTexture = false;
    }

    // вешаем текстуры из папки textures на материал модели
    void OnPostprocessMaterial(Material m)
    {
        if (!assetPath.StartsWith("Assets/Models")) return;
        if (m.name.Contains("Eyes")) return; // глаза светятся из кода

        string folder = Path.GetDirectoryName(assetPath).Replace('\\', '/') + "/textures/";
        string name = Path.GetFileNameWithoutExtension(assetPath); // например SongyOt_Shulmys

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + name + "_Albedo.png");
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + name + "_Normal.png");
        Texture2D metal = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + name + "_MetallicSmoothness.png");
        Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + name + "_AO.png");

        if (albedo != null)
        {
            m.SetTexture("_MainTex", albedo);
            m.color = Color.white;
        }
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
        }
        if (metal != null)
        {
            m.SetTexture("_MetallicGlossMap", metal);
            m.SetFloat("_SmoothnessTextureChannel", 0); // гладкость в альфе
            m.SetFloat("_GlossMapScale", 1f);
            m.EnableKeyword("_METALLICGLOSSMAP");
        }
        if (ao != null) m.SetTexture("_OcclusionMap", ao);
    }

    // если текстуры добавили после моделей - нажать это, модели заберут текстуры
    [MenuItem("Songy Ot/Переимпортировать модели")]
    static void Reimport()
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" });
        for (int i = 0; i < guids.Length; i++)
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guids[i]), ImportAssetOptions.ForceUpdate);
        Debug.Log("Модели переимпортированы: " + guids.Length);
    }
}
