using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// меню: Songy Ot -> Кадры для презентации
// расставляет героя и существ у костра и сохраняет картинки 1920x1080 в папку Screenshots (рядом с Assets)
// сцену не меняет - всё временное потом удаляется
public class ShowcaseShots
{
    static List<GameObject> temp = new List<GameObject>();
    static float creatureYaw = 180f; // как в GameManager.modelYaw

    [MenuItem("Songy Ot/Кадры для презентации")]
    static void Shoot()
    {
        Directory.CreateDirectory("Screenshots");

        Fire fire = Object.FindAnyObjectByType<Fire>();
        GameManager gm = Object.FindAnyObjectByType<GameManager>();
        Light moon = gm.moonLight;

        // запоминаем как было
        float oldInt = fire.fireLight.intensity, oldRange = fire.fireLight.range;
        Vector3 oldFlame = fire.flame.localScale;
        Color oldAmb = RenderSettings.ambientLight, oldFog = RenderSettings.fogColor, oldLightCol = fire.fireLight.color;
        float oldDens = RenderSettings.fogDensity, oldMoonInt = moon.intensity;
        Color oldMoonCol = moon.color;
        Quaternion oldMoonRot = moon.transform.rotation;

        // костёр горит хорошо
        fire.fireLight.intensity = 2.4f;
        fire.fireLight.range = 20f;
        fire.flame.localScale = Vector3.one * 0.9f;

        // руки героя опускаем (в редакторе ProceduralWalk не работает), потом вернём
        Animator heroAnim = Object.FindAnyObjectByType<PlayerMove>().GetComponentInChildren<Animator>();
        Transform la = null, ra = null;
        Quaternion laRot = Quaternion.identity, raRot = Quaternion.identity;
        if (heroAnim != null) heroAnim.Rebind(); // в редакторе аниматор надо "разбудить"
        if (heroAnim != null && heroAnim.isHuman)
        {
            la = heroAnim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            ra = heroAnim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            laRot = la.localRotation;
            raRot = ra.localRotation;
            ProceduralWalk.LowerArms(heroAnim, heroAnim.transform.parent);
        }

        GameObject camObj = new GameObject("ShotCam");
        temp.Add(camObj);
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.05f);
        cam.fieldOfView = 55f;

        // 1. герой у костра, вид из игры
        Shot(Camera.main, "01_hero_fire.png");

        // 1б. герой лицом к нам, свет костра на нём
        cam.fieldOfView = 40f;
        Look(camObj, new Vector3(1.6f, 1.5f, -1.2f), new Vector3(0, 1.1f, -6f));
        Shot(cam, "01b_hero_face.png");
        cam.fieldOfView = 55f;

        // 2. существа выходят из темноты к костру
        Creature("shulmys/SongyOt_Shulmys", new Vector3(-3.5f, 0, 5f));
        Creature("albasty/SongyOt_Albasty", new Vector3(3.5f, 0, 6.5f));
        Creature("zheztyrnak/SongyOt_Zheztyrnak", new Vector3(6.5f, 0, 2.5f));
        Creature("mystan/SongyOt_Mystan", new Vector3(-6.5f, 0, 2f));
        Creature("zhalmauyz/SongyOt_Zhalmauyz", new Vector3(0.5f, 0, 10f));
        Look(camObj, new Vector3(1.0f, 1.8f, -8.8f), new Vector3(0, 1.6f, 4f));
        Shot(cam, "02_creatures.png");
        Clear();

        // 3. Қара көлеңке нависает над аулом
        Creature("kara/SongyOt_KaraKolenke", new Vector3(0, 0, 6.5f));
        cam.fieldOfView = 60f;
        Look(camObj, new Vector3(-1.8f, 1.0f, -2.2f), new Vector3(0, 3.0f, 6.5f));
        fire.flame.gameObject.SetActive(false); // шар огня слишком близко к камере
        Shot(cam, "03_boss.png");
        fire.flame.gameObject.SetActive(true);
        Clear();

        // 4. портреты существ крупно
        string[] names = { "shulmys/SongyOt_Shulmys", "albasty/SongyOt_Albasty", "zheztyrnak/SongyOt_Zheztyrnak",
                           "mystan/SongyOt_Mystan", "zhalmauyz/SongyOt_Zhalmauyz", "kara/SongyOt_KaraKolenke" };
        float[] heights = { 1.6f, 2.3f, 2.0f, 1.55f, 3.4f, 5.6f };
        GameObject player = Object.FindAnyObjectByType<PlayerMove>().gameObject;
        player.SetActive(false); // чтобы герой не загораживал
        fire.flame.gameObject.SetActive(false);
        for (int i = 0; i < names.Length; i++)
        {
            Creature(names[i], new Vector3(0, 0, 4f));
            float h = heights[i];
            cam.fieldOfView = 40f;
            Look(camObj, new Vector3(0.8f, h * 0.55f, 4f - h * 1.6f - 1f), new Vector3(0, h * 0.5f, 4f));
            Shot(cam, "04_portrait_" + (i + 1) + ".png");
            Clear();
        }
        player.SetActive(true);
        fire.flame.gameObject.SetActive(true);

        // 5. аул ночью сверху, ловушки горят
        LightTrap[] traps = Object.FindObjectsByType<LightTrap>();
        for (int i = 0; i < traps.Length; i++) traps[i].trapLight.enabled = true;
        cam.fieldOfView = 55f;
        Look(camObj, new Vector3(0, 13f, -27f), new Vector3(0, 0, 2f));
        Shot(cam, "05_aul_night.png");
        for (int i = 0; i < traps.Length; i++) traps[i].trapLight.enabled = false;

        // 6. рассвет + человеческие следы у костра
        RenderSettings.ambientLight = new Color(0.6f, 0.55f, 0.5f);
        RenderSettings.fogDensity = 0.005f;
        RenderSettings.fogColor = new Color(1f, 0.75f, 0.5f);
        moon.color = new Color(1f, 0.85f, 0.6f);
        moon.intensity = 1.3f;
        moon.transform.rotation = Quaternion.Euler(15f, -40f, 0);
        fire.fireLight.color = new Color(1f, 0.8f, 0.3f);
        fire.fireLight.intensity = 6f;
        cam.backgroundColor = new Color(1f, 0.65f, 0.4f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Footprints(new Vector3(Mathf.Cos(a) * 3.2f, 0, Mathf.Sin(a) * 3.2f));
        }
        Look(camObj, new Vector3(2f, 4.5f, -8f), new Vector3(0, 0, 1f));
        Shot(cam, "06_dawn.png");

        // возвращаем всё как было
        Clear();
        Object.DestroyImmediate(camObj);
        temp.Clear();
        fire.fireLight.intensity = oldInt;
        fire.fireLight.range = oldRange;
        fire.fireLight.color = oldLightCol;
        fire.flame.localScale = oldFlame;
        RenderSettings.ambientLight = oldAmb;
        RenderSettings.fogColor = oldFog;
        RenderSettings.fogDensity = oldDens;
        moon.intensity = oldMoonInt;
        moon.color = oldMoonCol;
        moon.transform.rotation = oldMoonRot;
        if (la != null) la.localRotation = laRot;
        if (ra != null) ra.localRotation = raRot;

        Debug.Log("Кадры сохранены в папку Screenshots");
    }

    static void Creature(string name, Vector3 pos)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/" + name + ".fbx");
        if (model == null) return;

        GameObject root = new GameObject("tmp");
        root.transform.position = pos;
        Vector3 toFire = -pos;
        toFire.y = 0;
        root.transform.rotation = Quaternion.LookRotation(toFire);
        GameObject body = (GameObject)Object.Instantiate(model, root.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.Euler(0, creatureYaw, 0);
        temp.Add(root);

        Animator a = body.GetComponent<Animator>();
        if (a != null && a.isHuman) ProceduralWalk.LowerArms(a, root.transform);

        // светящиеся глаза
        Renderer[] rs = body.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < rs.Length; i++)
        {
            Material[] mats = rs[i].sharedMaterials;
            for (int j = 0; j < mats.Length; j++)
            {
                if (mats[j] != null && mats[j].name.Contains("Eyes"))
                {
                    Material m = new Material(mats[j]);
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", new Color(0.5f, 0.88f, 0.72f) * 3f);
                    mats[j] = m;
                }
            }
            rs[i].sharedMaterials = mats;
        }
    }

    static void Footprints(Vector3 pos)
    {
        for (int i = 0; i < 2; i++)
        {
            GameObject f = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(f.GetComponent<Collider>());
            f.transform.position = pos + new Vector3(i == 0 ? -0.15f : 0.15f, 0.01f, i == 0 ? 0 : 0.3f);
            f.transform.localScale = new Vector3(0.12f, 0.02f, 0.28f);
            Material m = new Material(Shader.Find("Standard"));
            m.color = new Color(0.2f, 0.17f, 0.15f);
            f.GetComponent<Renderer>().sharedMaterial = m;
            temp.Add(f);
        }
    }

    static void Look(GameObject cam, Vector3 from, Vector3 at)
    {
        cam.transform.position = from;
        cam.transform.rotation = Quaternion.LookRotation(at - from);
    }

    static void Clear()
    {
        for (int i = temp.Count - 1; i >= 0; i--)
        {
            if (temp[i] != null && temp[i].name != "ShotCam")
            {
                Object.DestroyImmediate(temp[i]);
                temp.RemoveAt(i);
            }
        }
    }

    static void Shot(Camera cam, string file)
    {
        RenderTexture rt = new RenderTexture(1920, 1080, 24);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        File.WriteAllBytes("Screenshots/" + file, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
