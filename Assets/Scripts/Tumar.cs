using System.Collections.Generic;
using UnityEngine;

// тұмар - защитный оберег. монстры не могут зайти в круг пока он не сгорит
// Қара көлеңке (босс) может его ломать
public class Tumar : MonoBehaviour
{
    public static List<Tumar> all = new List<Tumar>();

    public float radius = 4f;
    public float life = 25f;

    Transform amulet;
    Light glow;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    void Start()
    {
        amulet = transform.Find("amulet");
        glow = GetComponentInChildren<Light>();
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (amulet != null) amulet.Rotate(0, 60f * Time.deltaTime, 0, Space.World);

        // мигает когда скоро исчезнет
        if (glow != null)
        {
            if (life < 5f) glow.enabled = Mathf.Sin(Time.time * 15f) > 0;
        }

        if (life <= 0) Destroy(gameObject);
    }

    public static Tumar Create(Vector3 pos)
    {
        GameObject t = new GameObject("Тұмар");
        t.transform.position = new Vector3(pos.x, 0, pos.z);

        // палка
        GameObject stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(stick.GetComponent<Collider>());
        stick.transform.SetParent(t.transform);
        stick.transform.localPosition = new Vector3(0, 0.6f, 0);
        stick.transform.localScale = new Vector3(0.06f, 0.6f, 0.06f);
        stick.GetComponent<Renderer>().material.color = new Color(0.35f, 0.22f, 0.1f);

        // сам тұмар - треугольник из кубика повернутого (ну почти треугольник)
        GameObject am = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(am.GetComponent<Collider>());
        am.name = "amulet";
        am.transform.SetParent(t.transform);
        am.transform.localPosition = new Vector3(0, 1.3f, 0);
        am.transform.localRotation = Quaternion.Euler(0, 0, 45);
        am.transform.localScale = new Vector3(0.3f, 0.3f, 0.05f);
        Material m = new Material(Shader.Find("Standard"));
        m.color = new Color(0.9f, 0.7f, 0.2f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.8f, 0.5f, 0.1f));
        am.GetComponent<Renderer>().material = m;

        // круг на земле чтобы видно было зону
        GameObject circle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(circle.GetComponent<Collider>());
        circle.transform.SetParent(t.transform);
        circle.transform.localPosition = new Vector3(0, 0.01f, 0);
        circle.transform.localScale = new Vector3(8f, 0.005f, 8f);
        Material cm = new Material(Shader.Find("Standard"));
        cm.color = new Color(0.25f, 0.18f, 0.05f);
        circle.GetComponent<Renderer>().material = cm;

        // свет
        GameObject l = new GameObject("light");
        l.transform.SetParent(t.transform);
        l.transform.localPosition = new Vector3(0, 1.5f, 0);
        Light light = l.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.75f, 0.3f);
        light.range = 5f;
        light.intensity = 1.5f;

        return t.AddComponent<Tumar>();
    }
}
