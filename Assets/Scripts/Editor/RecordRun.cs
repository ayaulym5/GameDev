using UnityEditor;

// меню: запускает игру с автопилотом и записью кадров в папку Recording
public static class RecordRun
{
    [MenuItem("Songy Ot/Записать прохождение (бот)")]
    static void Run()
    {
        EditorPrefs.SetBool("SongyOt.AutoPlay", true);
        EditorApplication.isPlaying = true;
    }
}
