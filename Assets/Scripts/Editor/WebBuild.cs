using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// меню: Songy Ot -> Собрать для itch.io (WebGL)
// собирает игру для браузера в папку Builds/WebGL (рядом с Assets)
public class WebBuild
{
    [MenuItem("Songy Ot/Собрать для itch.io (WebGL)")]
    static void Build()
    {
        KeepShaderVariants();

        // itch.io отдаёт сжатые файлы без нужных заголовков,
        // поэтому включаем запасную распаковку в самом браузере
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 600;
        PlayerSettings.runInBackground = true;

        BuildPlayerOptions opts = new BuildPlayerOptions();
        opts.scenes = new string[] { "Assets/Scenes/Main.unity" };
        opts.locationPathName = "Builds/WebGL";
        opts.target = BuildTarget.WebGL;
        opts.options = BuildOptions.None;

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        if (report.summary.result == BuildResult.Succeeded)
            Debug.Log("WebGL готов: Builds/WebGL, размер " + (report.summary.totalSize / 1048576) + " МБ");
        else
            Debug.LogError("Сборка WebGL не удалась: " + report.summary.result);
    }

    // в коде мы включаем свечение (_EMISSION) у глаз, дров и тұмара прямо во время игры.
    // Unity при сборке выкидывает варианты шейдера, которые не использует ни один материал,
    // поэтому кладём в Resources материалы с этими вариантами, чтобы они попали в сборку
    static void KeepShaderVariants()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");

        Shader standard = Shader.Find("Standard");

        Material a = Keep("Assets/Resources/KeepEmission.mat", standard);
        a.EnableKeyword("_EMISSION");
        a.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        Material b = Keep("Assets/Resources/KeepEmissionMaps.mat", standard);
        b.EnableKeyword("_EMISSION");
        b.EnableKeyword("_NORMALMAP");
        b.EnableKeyword("_METALLICGLOSSMAP");
        b.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        EditorUtility.SetDirty(a);
        EditorUtility.SetDirty(b);
        AssetDatabase.SaveAssets();
    }

    static Material Keep(string path, Shader s)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(s);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }
}
