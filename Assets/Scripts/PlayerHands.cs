using System.Collections.Generic;
using UnityEngine;

// всё что герой делает руками: дрова, проверка, ловушки, тұмар
// E - взять/положить/зажечь, Q (держать) - проверить дрова, T - сделать тұмар
public class PlayerHands : MonoBehaviour
{
    public int maxWood = 3;
    public int jip = 0;            // сколько ниток
    public int jipForTumar = 2;
    public float goodWoodFuel = 18f;
    public float cursedWoodFuel = -15f;
    public float checkTime = 1.5f; // сколько держать Q
    public AudioClip pickupClip;
    public AudioClip feedClip;
    public AudioClip badClip;
    public AudioClip tumarClip;

    [HideInInspector] public List<Wood> carried = new List<Wood>();
    [HideInInspector] public string hint = "";
    [HideInInspector] public float checkProgress = 0f;

    Fire fire;

    void Start()
    {
        fire = FindAnyObjectByType<Fire>();
    }

    void Update()
    {
        hint = "";
        if (GameManager.instance.gameEnded) return;

        // нитки подбираем просто подойдя
        for (int i = Jip.all.Count - 1; i >= 0; i--)
        {
            Jip j = Jip.all[i];
            if (Dist(j.transform) < 1.5f)
            {
                jip++;
                Jip.all.RemoveAt(i);
                Destroy(j.gameObject);
                Sound(pickupClip);
                GameManager.instance.ShowMessage("+1 жіп");
            }
        }

        // если записка открыта - E закрывает её
        if (GameManager.instance.openNote != null)
        {
            hint = "E — жабу (закрыть)";
            if (Input.GetKeyDown(KeyCode.E)) GameManager.instance.openNote = null;
            return;
        }

        float dFire = Dist(fire.transform);
        Wood nearWood = NearestWood(2f);
        LightTrap nearTrap = NearestTrap(2.5f);
        Note nearNote = NearestNote(2f);
        bool usingQ = false;

        if (nearNote != null)
        {
            hint = "E — жазбаны оқу (прочитать записку)";
            if (Input.GetKeyDown(KeyCode.E)) nearNote.Read();
        }
        else if (dFire < 3.5f && carried.Count > 0)
        {
            hint = "E — отынды отқа салу (положить дрова в огонь)";
            if (Input.GetKeyDown(KeyCode.E)) Feed();
        }
        else if (nearTrap != null && !nearTrap.lit)
        {
            if (carried.Count > 0)
            {
                hint = "E — тұзақты жағу (зажечь ловушку, 1 полено)";
                if (Input.GetKeyDown(KeyCode.E)) LightTrapWithWood(nearTrap);
            }
            else hint = "Тұзаққа отын керек (нужны дрова)";
        }
        else if (nearWood != null)
        {
            if (nearWood.isChecked && nearWood.cursed)
            {
                hint = "Бұл отын қарғыс тиген! (проклятые, не бери)";
            }
            else
            {
                if (carried.Count < maxWood) hint = "E — алу (взять)";
                else hint = "Қолың толы (руки заняты)";

                if (!nearWood.isChecked) hint += "   |   Q (держать) — тексеру (проверить)";

                if (Input.GetKeyDown(KeyCode.E) && carried.Count < maxWood) Pick(nearWood);
            }

            // проверка дров - надо постоять и подержать Q, это время = риск
            if (nearWood != null && nearWood.gameObject.activeSelf && !nearWood.isChecked && Input.GetKey(KeyCode.Q))
            {
                usingQ = true;
                checkProgress += Time.deltaTime / checkTime;
                if (checkProgress >= 1f)
                {
                    nearWood.Check();
                    checkProgress = 0;
                }
            }
        }

        if (!usingQ) checkProgress = 0;

        if (Input.GetKeyDown(KeyCode.T)) MakeTumar();
    }

    public void Pick(Wood w)
    {
        carried.Add(w);
        w.gameObject.SetActive(false);
        Sound(pickupClip);
    }

    public void Feed()
    {
        int bad = 0;
        for (int i = 0; i < carried.Count; i++)
        {
            if (carried[i].cursed)
            {
                fire.AddFuel(cursedWoodFuel);
                bad++;
            }
            else fire.AddFuel(goodWoodFuel);
            Destroy(carried[i].gameObject);
        }
        carried.Clear();

        if (bad > 0)
        {
            Sound(badClip);
            GameManager.instance.ShowMessage("Қарғыс тиген отын! Түтін көлеңкелерді шақырды... (дым призвал теней)");
            for (int i = 0; i < bad; i++) GameManager.instance.SpawnMonster(false);
        }
        else
        {
            Sound(feedClip);
        }
    }

    public void LightTrapWithWood(LightTrap trap)
    {
        Wood w = carried[carried.Count - 1];
        carried.RemoveAt(carried.Count - 1);

        if (w.cursed)
        {
            Sound(badClip);
            GameManager.instance.ShowMessage("Отын жанбады, тек түтін... (дрова не загорелись)");
        }
        else
        {
            trap.Ignite();
        }
        Destroy(w.gameObject);
    }

    public void MakeTumar()
    {
        if (jip < jipForTumar)
        {
            GameManager.instance.ShowMessage("Тұмарға " + jipForTumar + " жіп керек (нужно " + jipForTumar + " нитки)");
            return;
        }
        jip -= jipForTumar;
        Tumar.Create(transform.position);
        Sound(tumarClip);
        GameManager.instance.ShowMessage("Тұмар жасалды (оберег создан)");
    }

    Wood NearestWood(float maxDist)
    {
        Wood best = null;
        float bestD = maxDist;
        for (int i = 0; i < Wood.all.Count; i++)
        {
            float d = Dist(Wood.all[i].transform);
            if (d < bestD)
            {
                bestD = d;
                best = Wood.all[i];
            }
        }
        return best;
    }

    Note NearestNote(float maxDist)
    {
        Note best = null;
        float bestD = maxDist;
        for (int i = 0; i < Note.all.Count; i++)
        {
            float d = Dist(Note.all[i].transform);
            if (d < bestD)
            {
                bestD = d;
                best = Note.all[i];
            }
        }
        return best;
    }

    LightTrap NearestTrap(float maxDist)
    {
        LightTrap best = null;
        float bestD = maxDist;
        for (int i = 0; i < LightTrap.all.Count; i++)
        {
            float d = Dist(LightTrap.all[i].transform);
            if (d < bestD)
            {
                bestD = d;
                best = LightTrap.all[i];
            }
        }
        return best;
    }

    float Dist(Transform t)
    {
        Vector3 a = transform.position;
        Vector3 b = t.position;
        a.y = 0;
        b.y = 0;
        return Vector3.Distance(a, b);
    }

    void Sound(AudioClip c)
    {
        if (c != null) AudioSource.PlayClipAtPoint(c, transform.position);
    }
}
