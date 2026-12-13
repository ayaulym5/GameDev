using System.Collections.Generic;
using UnityEngine;

// световая ловушка (жарық тұзақ). зажигаешь дровами -> монстры идут на свет и сгорают
// но пока горит, она тянет монстров в эту сторону (риск если ты рядом)
public class LightTrap : MonoBehaviour
{
    public static List<LightTrap> all = new List<LightTrap>();

    public Light trapLight;
    public float burnTime = 20f;
    public float lureRadius = 15f; // с какого расстояния монстры видят ловушку
    public AudioClip igniteClip;
    public AudioClip catchClip;

    [HideInInspector] public bool lit = false;
    float timer = 0f;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    void Start()
    {
        if (trapLight != null) trapLight.enabled = false;
    }

    void Update()
    {
        if (!lit) return;

        timer -= Time.deltaTime;
        if (trapLight != null) trapLight.intensity = 3f + Random.Range(-0.4f, 0.4f);
        if (timer <= 0) TurnOff();
    }

    public void Ignite()
    {
        lit = true;
        timer = burnTime;
        if (trapLight != null) trapLight.enabled = true;
        if (igniteClip != null) AudioSource.PlayClipAtPoint(igniteClip, transform.position);
    }

    public void TurnOff()
    {
        lit = false;
        if (trapLight != null) trapLight.enabled = false;
    }

    public void Catch(Monster m)
    {
        if (catchClip != null) AudioSource.PlayClipAtPoint(catchClip, transform.position);

        if (m.isBoss)
        {
            // босса ловушка не убивает, только отпугивает
            m.Scare(4f);
            GameManager.instance.ShowMessage("Қара көлеңке тұзақты сындырды!");
        }
        else
        {
            m.Burn();
            GameManager.instance.ShowMessage("Тұзаққа түсті! (попался в ловушку)");
        }
        TurnOff();
    }
}
