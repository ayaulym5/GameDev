using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// меню сверху: Songy Ot -> Собрать сцену
// собирает аул из простых фигур, чтобы не расставлять всё руками каждый раз
public class SceneBuilder
{
    [MenuItem("Songy Ot/Собрать сцену")]
    static void Build()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ночь
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.08f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.05f);
        RenderSettings.fogDensity = 0.04f;

        Material ground = Mat("Ground", new Color(0.12f, 0.1f, 0.07f), false);
        Material stone = Mat("Stone", new Color(0.3f, 0.3f, 0.3f), false);
        Material log = Mat("Log", new Color(0.3f, 0.2f, 0.1f), false);
        Material flameMat = Mat("Flame", new Color(1f, 0.5f, 0.1f), true);
        Material felt = Mat("Felt", new Color(0.75f, 0.7f, 0.6f), false);
        Material roof = Mat("Roof", new Color(0.6f, 0.55f, 0.45f), false);
        Material door = Mat("Door", new Color(0.35f, 0.15f, 0.08f), false);
        Material chapan = Mat("Chapan", new Color(0.45f, 0.08f, 0.08f), false);
        Material white = Mat("Kalpak", new Color(0.9f, 0.9f, 0.85f), false);
        Material paper = Mat("Paper", new Color(0.9f, 0.8f, 0.55f), true);
        Material trapMat = Mat("Trap", new Color(0.25f, 0.2f, 0.15f), false);

        // луна
        GameObject moon = new GameObject("Ай (луна)");
        Light moonLight = moon.AddComponent<Light>();
        moonLight.type = LightType.Directional;
        moonLight.color = new Color(0.5f, 0.6f, 1f);
        moonLight.intensity = 0.1f;
        moonLight.shadows = LightShadows.Soft;
        moon.transform.rotation = Quaternion.Euler(50, -30, 0);

        // земля
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Дала (земля)";
        plane.transform.localScale = new Vector3(12, 1, 12);
        plane.GetComponent<Renderer>().sharedMaterial = ground;

        // ===== костёр =====
        GameObject fireObj = new GameObject("Ошақ (костёр)");
        Fire fire = fireObj.AddComponent<Fire>();
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;
            GameObject s = Prim(PrimitiveType.Sphere, fireObj.transform, new Vector3(Mathf.Cos(a) * 1.1f, 0.1f, Mathf.Sin(a) * 1.1f), Vector3.one * 0.45f, stone);
            s.name = "тас";
        }
        for (int i = 0; i < 3; i++)
        {
            GameObject l = Prim(PrimitiveType.Cylinder, fireObj.transform, new Vector3(0, 0.15f, 0), new Vector3(0.15f, 0.6f, 0.15f), log);
            l.transform.localRotation = Quaternion.Euler(80, i * 60f, 0);
            Object.DestroyImmediate(l.GetComponent<Collider>());
        }
        GameObject flame = Prim(PrimitiveType.Sphere, fireObj.transform, new Vector3(0, 0.6f, 0), Vector3.one, flameMat);
        flame.name = "жалын (пламя)";
        Object.DestroyImmediate(flame.GetComponent<Collider>());

        GameObject fl = new GameObject("FireLight");
        fl.transform.SetParent(fireObj.transform);
        fl.transform.localPosition = new Vector3(0, 1.3f, 0);
        Light fireLight = fl.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, 0.55f, 0.2f);
        fireLight.shadows = LightShadows.Soft;

        AudioSource fireSound = fireObj.AddComponent<AudioSource>();
        fireSound.loop = true;
        fireSound.spatialBlend = 1f;

        fire.fireLight = fireLight;
        fire.flame = flame.transform;
        fire.fireSound = fireSound;

        // ===== юрты (киіз үй) =====
        for (int i = 0; i < 7; i++)
        {
            float a = (i * 360f / 7f + 20f) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(a) * 20f, 0, Mathf.Sin(a) * 20f);
            MakeYurt(pos, felt, roof, door);

            // у 6 юрт лежат записки жителей
            if (i < Note.texts.Length)
            {
                Vector3 notePos = pos - pos.normalized * 5f;
                GameObject note = GameObject.CreatePrimitive(PrimitiveType.Cube);
                note.name = "Жазба " + (i + 1);
                note.transform.position = new Vector3(notePos.x, 0.8f, notePos.z);
                note.transform.localScale = new Vector3(0.4f, 0.05f, 0.3f);
                note.transform.rotation = Quaternion.Euler(20, 0, 0);
                Object.DestroyImmediate(note.GetComponent<Collider>());
                note.GetComponent<Renderer>().sharedMaterial = paper;
                note.AddComponent<Note>().id = i;
            }
        }

        // ===== световые ловушки =====
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + i * 90f) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(a) * 12f, 0, Mathf.Sin(a) * 12f);
            GameObject trap = new GameObject("Жарық тұзақ " + (i + 1));
            trap.transform.position = pos;
            Prim(PrimitiveType.Cube, trap.transform, new Vector3(0, 0.15f, 0), new Vector3(1f, 0.3f, 1f), trapMat);
            GameObject torchModel = Model("torch/SongyOt_Torch");
            if (torchModel != null)
            {
                // факел из модели, увеличиваем в 2 раза (он 0.75 м)
                GameObject torch = (GameObject)PrefabUtility.InstantiatePrefab(torchModel);
                torch.transform.SetParent(trap.transform);
                torch.transform.localPosition = new Vector3(0, 0.3f, 0);
                torch.transform.localScale = Vector3.one * 2f;
            }
            else
            {
                Prim(PrimitiveType.Cylinder, trap.transform, new Vector3(0, 0.8f, 0), new Vector3(0.12f, 0.5f, 0.12f), log);
                Prim(PrimitiveType.Sphere, trap.transform, new Vector3(0, 1.35f, 0), new Vector3(0.5f, 0.25f, 0.5f), stone);
            }

            GameObject tl = new GameObject("TrapLight");
            tl.transform.SetParent(trap.transform);
            tl.transform.localPosition = new Vector3(0, 1.8f, 0);
            Light light = tl.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.85f, 0.4f);
            light.range = 8f;
            light.intensity = 3f;
            light.enabled = false;

            LightTrap lt = trap.AddComponent<LightTrap>();
            lt.trapLight = light;
        }

        // ===== герой =====
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Батыр (игрок)";
        player.transform.position = new Vector3(0, 1.1f, -6f);
        Object.DestroyImmediate(player.GetComponent<Collider>());
        player.GetComponent<Renderer>().sharedMaterial = chapan;
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.4f;
        GameObject heroModel = Model("hero/SongyOt_Hero");
        if (heroModel != null)
        {
            // модель героя внутри капсулы, саму капсулу прячем
            GameObject hero = (GameObject)PrefabUtility.InstantiatePrefab(heroModel);
            hero.transform.SetParent(player.transform);
            hero.transform.localPosition = new Vector3(0, -1f, 0); // ноги на земле
            hero.transform.localRotation = Quaternion.Euler(0, 180f, 0); // модели из блендера смотрят назад
            player.GetComponent<MeshRenderer>().enabled = false;
            player.AddComponent<ProceduralWalk>();
        }
        else
        {
            GameObject hat = Prim(PrimitiveType.Cylinder, player.transform, new Vector3(0, 1.05f, 0), new Vector3(0.6f, 0.12f, 0.6f), white);
            hat.name = "қалпақ";
            Object.DestroyImmediate(hat.GetComponent<Collider>());
        }

        GameObject pivot = new GameObject("CamPivot");
        pivot.transform.SetParent(player.transform);
        pivot.transform.localPosition = new Vector3(0, 1.5f, 0);
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.SetParent(pivot.transform);
        camObj.transform.localPosition = new Vector3(0.6f, 0.5f, -5f);
        camObj.transform.localRotation = Quaternion.identity;
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.05f);
        camObj.AddComponent<AudioListener>();

        PlayerMove pm = player.AddComponent<PlayerMove>();
        pm.camPivot = pivot.transform;
        player.AddComponent<PlayerHands>();
        player.AddComponent<PlayerHealth>();
        Dombra dombra = player.AddComponent<Dombra>();
        GameObject dl = new GameObject("DombraFlash");
        dl.transform.SetParent(player.transform);
        dl.transform.localPosition = new Vector3(0, 1f, 0);
        Light dLight = dl.AddComponent<Light>();
        dLight.type = LightType.Point;
        dLight.color = new Color(0.6f, 0.8f, 1f);
        dLight.range = 8f;
        dLight.intensity = 0f;
        dombra.flash = dLight;

        // ===== менеджер =====
        GameObject gm = new GameObject("GameManager");
        GameManager manager = gm.AddComponent<GameManager>();
        manager.moonLight = moonLight;
        manager.wave1Models = Models("shulmys/SongyOt_Shulmys");
        manager.wave2Models = Models("shulmys/SongyOt_Shulmys", "albasty/SongyOt_Albasty");
        manager.wave3Models = Models("albasty/SongyOt_Albasty", "zheztyrnak/SongyOt_Zheztyrnak", "mystan/SongyOt_Mystan");
        manager.eliteModel = Model("zhalmauyz/SongyOt_Zhalmauyz");
        manager.bossPrefab = Model("kara/SongyOt_KaraKolenke");
        manager.woodModel = Model("firewood/SongyOt_Firewood");
        AudioSource music = gm.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = true;
        music.volume = 0.5f;
        manager.nightMusic = music;

        string path = "Assets/Scenes/Main.unity";
        EditorSceneManager.SaveScene(scene, path);
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene(path, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Сцена собрана: " + path);
    }

    // загрузить модель из Assets/Models (если её нет - вернёт null)
    static GameObject Model(string name)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/" + name + ".fbx");
    }

    static GameObject[] Models(params string[] names)
    {
        System.Collections.Generic.List<GameObject> list = new System.Collections.Generic.List<GameObject>();
        for (int i = 0; i < names.Length; i++)
        {
            GameObject g = Model(names[i]);
            if (g != null) list.Add(g);
        }
        return list.ToArray();
    }

    static void MakeYurt(Vector3 pos, Material felt, Material roof, Material door)
    {
        GameObject y = new GameObject("Киіз үй (юрта)");
        y.transform.position = pos;
        // дверь смотрит на костёр
        Vector3 toCenter = -pos;
        toCenter.y = 0;
        y.transform.rotation = Quaternion.LookRotation(toCenter);

        Prim(PrimitiveType.Cylinder, y.transform, new Vector3(0, 1.2f, 0), new Vector3(7f, 1.2f, 7f), felt);
        GameObject r = Prim(PrimitiveType.Sphere, y.transform, new Vector3(0, 2.4f, 0), new Vector3(7.2f, 3f, 7.2f), roof);
        Object.DestroyImmediate(r.GetComponent<Collider>());
        GameObject sh = Prim(PrimitiveType.Cylinder, y.transform, new Vector3(0, 3.9f, 0), new Vector3(1.2f, 0.1f, 1.2f), door);
        sh.name = "шаңырақ";
        Object.DestroyImmediate(sh.GetComponent<Collider>());
        GameObject d = Prim(PrimitiveType.Cube, y.transform, new Vector3(0, 0.9f, 3.45f), new Vector3(1.2f, 1.8f, 0.2f), door);
        d.name = "есік";
    }

    static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.transform.SetParent(parent);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    static Material Mat(string name, Color c, bool glow)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        if (glow)
        {
            // светящиеся вещи (огонь, записки) - без освещения, всегда яркие
            m.shader = Shader.Find("Unlit/Color");
            m.color = c;
        }
        else
        {
            m.shader = Shader.Find("Standard");
        }
        EditorUtility.SetDirty(m);
        return m;
    }
}
