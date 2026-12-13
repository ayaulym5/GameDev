using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// тень (көлеңке). идёт к костру и тушит его, если герой рядом - нападает на героя
// чем ярче костёр, тем быстрее они к нему идут
public class Monster : MonoBehaviour
{
    public static List<Monster> all = new List<Monster>();
    public static int footprints = 0; // сколько следов осталось (для концовки)

    public float speed = 2.2f;
    public float fireDamage = 6f;    // сколько топлива тушит в секунду
    public float playerDamage = 8f; // урон герою в секунду
    public bool isBoss = false;
    public float fireReach = 2.5f;   // с какого расстояния тушит костёр
    public float hitReach = 1.5f;    // с какого расстояния бьёт героя
    public bool bob = true;          // качаться как призрак (для капсул)
    public AudioClip screamClip;

    float fleeTimer = 0f;
    float chasePlayerTimer = 0f;
    bool dying = false;
    float baseY;
    float bobOffset; // чтобы все тени качались не одинаково

    Fire fire;
    Transform player;
    PlayerHealth hp;
    Animator anim;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    void Start()
    {
        fire = FindAnyObjectByType<Fire>();
        hp = FindAnyObjectByType<PlayerHealth>();
        player = hp.transform;
        baseY = transform.position.y;
        bobOffset = Random.Range(0f, 10f);
        anim = GetComponentInChildren<Animator>();

        // глаза у моделей (материал *_Eyes) светятся в темноте
        Renderer[] rs = GetComponentsInChildren<Renderer>();
        for (int i = 0; i < rs.Length; i++)
        {
            Material[] mats = rs[i].materials;
            for (int j = 0; j < mats.Length; j++)
            {
                if (mats[j].name.Contains("Eyes"))
                {
                    mats[j].EnableKeyword("_EMISSION");
                    mats[j].SetColor("_EmissionColor", new Color(0.5f, 0.88f, 0.72f) * 3f); // #7FE0B8
                }
            }
        }
    }

    void Update()
    {
        if (dying) return;
        if (GameManager.instance.gameEnded) return;

        float dt = Time.deltaTime;
        fleeTimer -= dt;
        chasePlayerTimer -= dt;

        float distPlayer = Flat(player.position - transform.position).magnitude;
        float distFire = Flat(fire.transform.position - transform.position).magnitude;

        // куда идём: ловушка > игрок (если близко или услышал домбру) > костёр
        Vector3 target = fire.transform.position;
        LightTrap trap = FindLitTrap();
        if (trap != null) target = trap.transform.position;
        else if (distPlayer < 5f || chasePlayerTimer > 0) target = player.position;

        float curSpeed = speed * (0.6f + fire.Brightness() * 0.8f);
        Vector3 dir = Flat(target - transform.position).normalized;

        // убегаем от героя
        if (fleeTimer > 0)
        {
            dir = Flat(transform.position - player.position).normalized;
            curSpeed = speed * 1.8f;
        }

        // тұмар не пускает
        for (int i = 0; i < Tumar.all.Count; i++)
        {
            Tumar t = Tumar.all[i];
            Vector3 away = Flat(transform.position - t.transform.position);
            if (away.magnitude < t.radius)
            {
                dir = away.normalized;
                if (isBoss) t.life -= 3f * dt; // босс ломает тұмар
            }
        }

        transform.position += dir * curSpeed * dt;
        if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);

        // покачивается как призрак
        if (bob)
        {
            Vector3 p = transform.position;
            p.y = baseY + Mathf.Sin(Time.time * 3f + bobOffset) * 0.1f;
            transform.position = p;
        }

        // параметры для Animator (если есть): float "Speed", bool "Flee"
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            anim.SetFloat("Speed", curSpeed);
            anim.SetBool("Flee", fleeTimer > 0);
        }

        if (fleeTimer > 0) return;

        // атакуем
        if (distFire < fireReach) fire.AddFuel(-fireDamage * dt);
        if (distPlayer < hitReach) hp.TakeDamage(playerDamage * dt);

        if (trap != null && Flat(trap.transform.position - transform.position).magnitude < 1.5f)
            trap.Catch(this);
    }

    LightTrap FindLitTrap()
    {
        LightTrap best = null;
        float bestDist = 9999f;
        for (int i = 0; i < LightTrap.all.Count; i++)
        {
            LightTrap t = LightTrap.all[i];
            if (!t.lit) continue;
            float d = Flat(t.transform.position - transform.position).magnitude;
            if (d < t.lureRadius && d < bestDist)
            {
                best = t;
                bestDist = d;
            }
        }
        return best;
    }

    Vector3 Flat(Vector3 v)
    {
        v.y = 0;
        return v;
    }

    public void Scare(float time)
    {
        fleeTimer = time;
        if (screamClip != null) AudioSource.PlayClipAtPoint(screamClip, transform.position);
    }

    public void HearDombra(Vector3 from, float radius)
    {
        float d = Flat(from - transform.position).magnitude;
        if (d < radius) Scare(isBoss ? 1.5f : 3f);   // близко - страшно, убегает
        else if (d < radius * 3f) chasePlayerTimer = 5f; // далеко - услышал и идёт на звук
    }

    // сгорает и оставляет следы
    public void Burn()
    {
        if (dying) return;
        dying = true;
        StartCoroutine(BurnRoutine());
    }

    IEnumerator BurnRoutine()
    {
        if (screamClip != null) AudioSource.PlayClipAtPoint(screamClip, transform.position);

        Renderer[] rs = GetComponentsInChildren<Renderer>();
        Vector3 startScale = transform.localScale;
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime;
            transform.localScale = startScale * (1f - t);
            for (int i = 0; i < rs.Length; i++)
                rs[i].material.color = Color.Lerp(Color.black, Color.gray, t); // в пепел
            yield return null;
        }

        LeaveFootprints();
        Destroy(gameObject);
    }

    void LeaveFootprints()
    {
        Vector3 right = Flat(transform.right).normalized;
        Vector3 fwd = Flat(transform.forward).normalized;
        for (int i = 0; i < 2; i++)
        {
            GameObject f = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(f.GetComponent<Collider>());
            f.name = "Із (след)";
            float side = (i == 0) ? -0.15f : 0.15f;
            float front = (i == 0) ? 0f : 0.3f;
            Vector3 pos = transform.position + right * side + fwd * front;
            pos.y = 0.01f;
            f.transform.position = pos;
            f.transform.rotation = Quaternion.LookRotation(fwd);
            f.transform.localScale = new Vector3(0.12f, 0.02f, 0.28f);
            f.GetComponent<Renderer>().material.color = new Color(0.25f, 0.22f, 0.2f);
        }
        footprints++;
    }
}
