using System.Collections.Generic;
using UnityEngine;

// дрова (отын). некоторые проклятые - снаружи не отличить, надо проверять (Q)
public class Wood : MonoBehaviour
{
    public static List<Wood> all = new List<Wood>();

    public bool cursed = false;
    public bool isChecked = false;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public void Check()
    {
        isChecked = true;
        Renderer[] rs = GetComponentsInChildren<Renderer>();
        for (int i = 0; i < rs.Length; i++)
        {
            Material m = rs[i].material;
            m.EnableKeyword("_EMISSION");
            if (cursed)
            {
                m.color = new Color(0.6f, 0.3f, 0.8f);
                m.SetColor("_EmissionColor", new Color(0.3f, 0f, 0.4f));
            }
            else
            {
                m.color = new Color(1f, 0.85f, 0.6f);
                m.SetColor("_EmissionColor", new Color(0.25f, 0.15f, 0.03f));
            }
        }

        if (cursed) GameManager.instance.ShowMessage("Қарғыс тиген отын! (проклятые дрова)");
        else GameManager.instance.ShowMessage("Құрғақ отын (сухие дрова)");
    }

    // делаем полено из цилиндра, чтобы не нужен был префаб
    public static Wood Create(Vector3 pos, bool cursed, GameObject model)
    {
        // если есть модель вязанки - берём её
        if (model != null)
        {
            GameObject obj = Object.Instantiate(model);
            obj.name = "Отын";
            obj.transform.position = new Vector3(pos.x, 0f, pos.z);
            obj.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            Renderer[] rs = obj.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < rs.Length; i++)
            {
                // чуть светится, иначе ночью вообще не видно
                rs[i].material.EnableKeyword("_EMISSION");
                rs[i].material.SetColor("_EmissionColor", new Color(0.1f, 0.06f, 0.02f));
            }
            Wood wood = obj.AddComponent<Wood>();
            wood.cursed = cursed;
            return wood;
        }

        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(g.GetComponent<Collider>());
        g.name = "Отын";
        g.transform.position = new Vector3(pos.x, 0.2f, pos.z);
        g.transform.localScale = new Vector3(0.25f, 0.5f, 0.25f);
        g.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 90f);

        Material m = new Material(Shader.Find("Standard"));
        m.color = new Color(0.45f, 0.3f, 0.15f);
        // чуть светится, иначе ночью вообще не видно
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.12f, 0.07f, 0.02f));
        g.GetComponent<Renderer>().material = m;

        Wood w = g.AddComponent<Wood>();
        w.cursed = cursed;
        return w;
    }
}
