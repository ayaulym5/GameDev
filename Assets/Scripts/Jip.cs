using System.Collections.Generic;
using UnityEngine;

// жіп - нитки, из них делаем тұмар. подбираются просто если подойти
public class Jip : MonoBehaviour
{
    public static List<Jip> all = new List<Jip>();

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    void Update()
    {
        // крутится чтобы было заметно
        transform.Rotate(0, 90f * Time.deltaTime, 0);
    }

    public static Jip Create(Vector3 pos)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(g.GetComponent<Collider>());
        g.name = "Жіп";
        g.transform.position = new Vector3(pos.x, 0.4f, pos.z);
        g.transform.localScale = new Vector3(0.35f, 0.25f, 0.35f);

        Material m = new Material(Shader.Find("Standard"));
        m.color = new Color(0.8f, 0.1f, 0.1f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.5f, 0.05f, 0.05f));
        g.GetComponent<Renderer>().material = m;

        return g.AddComponent<Jip>();
    }
}
