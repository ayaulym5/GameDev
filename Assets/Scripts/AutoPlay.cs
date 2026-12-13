#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

// Автопилот для записи видео прохождения. Работает ТОЛЬКО в редакторе
// (меню Songy Ot -> Записать прохождение). В сборку игры не попадает.
// Бот сам собирает и проверяет дрова, кормит огонь, играет на домбре,
// а каждый кадр сохраняется в папку Recording рядом с Assets.
public class AutoPlay : MonoBehaviour
{
    public static string folder;

    PlayerMove move;
    PlayerHands hands;
    PlayerHealth health;
    Dombra dombra;
    Fire fire;
    CharacterController cc;
    Animator anim;

    Wood targetWood;
    float woodTime = 0f;
    Jip lastJip;
    Wood skipWood;
    float jipTime = 0f;
    float checkTimer = 0f;
    float fallSpeed = 0f;
    Vector3 lastPos;
    float stuckTimer = 0f;
    float sideStep = 0f;
    float sideDir = 1f;
    bool noteRead = false;
    float noteTimer = 0f;
    float endTimer = 0f;
    int frame = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!UnityEditor.EditorPrefs.GetBool("SongyOt.AutoPlay", false)) return;
        UnityEditor.EditorPrefs.SetBool("SongyOt.AutoPlay", false);
        new GameObject("AutoPlay (бот)").AddComponent<AutoPlay>();
    }

    void Start()
    {
        move = FindAnyObjectByType<PlayerMove>();
        hands = move.GetComponent<PlayerHands>();
        health = move.GetComponent<PlayerHealth>();
        dombra = move.GetComponent<Dombra>();
        if (dombra == null) dombra = FindAnyObjectByType<Dombra>();
        fire = FindAnyObjectByType<Fire>();
        cc = move.GetComponent<CharacterController>();
        anim = move.GetComponentInChildren<Animator>();
        PlayerMove.botControl = true;
        lastPos = move.transform.position;

        folder = Path.Combine(Application.dataPath, "../Recording");
        if (Directory.Exists(folder))
            foreach (string f in Directory.GetFiles(folder)) File.Delete(f);
        Directory.CreateDirectory(folder);

        Time.captureFramerate = 30; // игра идёт ровно по 1/30 секунды за кадр
        StartCoroutine(Record());
    }

    void OnDestroy()
    {
        PlayerMove.botControl = false;
        Time.captureFramerate = 0;
    }

    IEnumerator Record()
    {
        while (true)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, "f" + frame.ToString("00000") + ".jpg"), tex.EncodeToJPG(88));
            Destroy(tex);
            frame++;
        }
    }

    void Update()
    {
        GameManager gm = GameManager.instance;
        if (gm.gameEnded)
        {
            Walk(Vector3.zero, false);
            endTimer += Time.deltaTime;
            if (endTimer > 12f)
            {
                File.WriteAllText(Path.Combine(folder, "done.txt"), gm.phase + " " + frame);
                UnityEditor.EditorApplication.isPlaying = false;
            }
            return;
        }

        // записка открыта - читаем пару секунд
        if (gm.openNote != null)
        {
            Walk(Vector3.zero, false);
            noteTimer += Time.deltaTime;
            if (noteTimer > 3.5f) { gm.openNote = null; noteRead = true; }
            return;
        }

        Vector3 me = Flat(move.transform.position);
        Vector3 firePos = Flat(fire.transform.position);
        float dFire = Vector3.Distance(me, firePos);

        // 1) домбра: монстр рядом с нами
        Monster near = NearestMonster(me);
        if (near != null && Vector3.Distance(me, Flat(near.transform.position)) < 7f && dombra.cd <= 0 && gm.dombraWorks)
            dombra.Play();

        // 1б) монстр вплотную, а домбра перезаряжается - убегаем от него
        if (near != null)
        {
            Vector3 mp = Flat(near.transform.position);
            float dm = Vector3.Distance(me, mp);
            if (dm < 5f && (dombra.cd > 0 || !gm.dombraWorks) && health.hp < 50f && !(hands.carried.Count > 0 && fire.fuel < 45f))
            {
                Vector3 away = (me - mp).normalized;
                Vector3 toFire = (firePos - me).normalized;
                // бежим от монстра, по возможности в сторону огня (там лечимся)
                Vector3 dir = Vector3.Dot(away, toFire) > -0.3f ? (away + toFire).normalized : away;
                Walk(me + dir * 5f, true);
                return;
            }
        }

        // 2) тұмар у костра
        if (hands.jip >= hands.jipForTumar && Tumar.all.Count == 0 && dFire < 3f && gm.phase != GameManager.Phase.Intro)
            hands.MakeTumar();

        // 3) монстр тушит костёр, а мы далеко - бежим к огню
        Monster atFire = NearestMonster(firePos);
        bool fireInDanger = atFire != null && Vector3.Distance(Flat(atFire.transform.position), firePos) < 6f;

        // 4) кормим огонь
        bool lowHp = health.hp < 40f;
        bool needFeed = hands.carried.Count > 0 &&
            ((hands.carried.Count >= hands.maxWood && (Monster.all.Count == 0 || BestTrap(me) == null) && fire.fuel < 85f) || fire.fuel < 75f || GoodWoodCount() == 0 || lowHp ||
             (fireInDanger && fire.fuel < 80f));
        if (needFeed || (lowHp && hands.carried.Count == 0) || (fireInDanger && dombra.cd <= 0 && gm.dombraWorks))
        {
            if (dFire > 2.5f) Walk(firePos, true);
            else
            {
                Walk(Vector3.zero, false);
                if (hands.carried.Count > 0) hands.Feed();
            }
            return;
        }

        // в начале покажем записку жителей
        if (!noteRead && gm.phase == GameManager.Phase.Intro && Note.all.Count > 0)
        {
            Note n = Note.all[0];
            Vector3 np = Flat(n.transform.position);
            if (Vector3.Distance(me, np) > 1.5f) { Walk(np, true); return; }
            n.Read();
            noteTimer = 0;
            return;
        }

        // 4б) ловушки: пока есть монстры, держим тұзақтар зажжёнными (они сжигают монстров)
        if (hands.carried.Count > 0 && Monster.all.Count > 0 && fire.fuel > 30f)
        {
            LightTrap tr = BestTrap(me);
            if (tr != null)
            {
                Vector3 tp = Flat(tr.transform.position);
                if (Vector3.Distance(me, tp) > 2f) { Walk(tp, true); return; }
                Walk(Vector3.zero, false);
                hands.LightTrapWithWood(tr);
                return;
            }
        }

        // 5) нитки рядом - подбираем
        Jip j = NearestJip(me);
        if (j != null && j == lastJip) jipTime += Time.deltaTime; else { lastJip = j; jipTime = 0; }
        if (j != null && jipTime < 6f && hands.carried.Count == 0 && fire.fuel > 50f && Vector3.Distance(me, Flat(j.transform.position)) < 12f)
        {
            Walk(Flat(j.transform.position), true);
            return;
        }

        // 6) дрова
        if (targetWood == null || !targetWood.gameObject.activeSelf || (targetWood.isChecked && targetWood.cursed))
        {
            targetWood = NearestGoodWood(me);
            checkTimer = 0;
            woodTime = 0;
        }
        // не можем дойти до полена 8 секунд (застряло за юртой) - берём другое
        woodTime += Time.deltaTime;
        if (targetWood != null && woodTime > 8f && Vector3.Distance(me, Flat(targetWood.transform.position)) > 1.4f)
        {
            skipWood = targetWood;
            targetWood = null;
            woodTime = 0;
        }

        if (targetWood != null && hands.carried.Count < hands.maxWood)
        {
            Vector3 wp = Flat(targetWood.transform.position);
            if (Vector3.Distance(me, wp) > 1.4f)
            {
                Walk(wp, true);
                return;
            }
            Walk(Vector3.zero, false);
            if (!targetWood.isChecked)
            {
                // держим Q
                checkTimer += Time.deltaTime;
                hands.checkProgress = checkTimer / hands.checkTime;
                if (checkTimer >= hands.checkTime)
                {
                    targetWood.Check();
                    checkTimer = 0;
                    hands.checkProgress = 0;
                }
                return;
            }
            hands.Pick(targetWood);
            targetWood = null;
            return;
        }

        // делать нечего - возвращаемся к огню
        if (hands.carried.Count > 0 || dFire > 4f) Walk(firePos, true);
        else Walk(Vector3.zero, false);
    }

    void Walk(Vector3 target, bool go)
    {
        Transform t = move.transform;
        Vector3 dir = Vector3.zero;
        if (go)
        {
            dir = target - Flat(t.position);
            if (dir.magnitude < 0.3f) dir = Vector3.zero;
            else dir.Normalize();
        }

        // застряли об юрту или ловушку - шаг в сторону
        if (sideStep > 0)
        {
            sideStep -= Time.deltaTime;
            dir = (dir + t.right * sideDir * 1.5f).normalized;
        }

        if (dir != Vector3.zero)
        {
            Quaternion want = Quaternion.LookRotation(dir);
            t.rotation = Quaternion.RotateTowards(t.rotation, want, 300f * Time.deltaTime);
        }

        float s = move.runSpeed;
        if (hands.carried.Count >= hands.maxWood) s *= 0.7f;

        if (cc.isGrounded) fallSpeed = -1f;
        else fallSpeed -= 20f * Time.deltaTime;

        cc.Move((dir * s + Vector3.up * fallSpeed) * Time.deltaTime);
        if (anim != null && anim.runtimeAnimatorController != null) anim.SetFloat("Speed", dir.magnitude * s);

        // проверка "застряли"
        if (go && dir != Vector3.zero)
        {
            if (Vector3.Distance(t.position, lastPos) < 0.05f) stuckTimer += Time.deltaTime;
            else stuckTimer = 0;
            if (stuckTimer > 0.4f)
            {
                sideStep = 0.6f;
                sideDir = -sideDir;
                stuckTimer = 0;
            }
        }
        lastPos = t.position;
    }

    Monster NearestMonster(Vector3 p)
    {
        Monster best = null;
        float bestD = 9999f;
        foreach (Monster m in Monster.all)
        {
            float d = Vector3.Distance(p, Flat(m.transform.position));
            if (d < bestD) { bestD = d; best = m; }
        }
        return best;
    }

    // незажжённая ловушка, к которой ближе всего идут монстры
    LightTrap BestTrap(Vector3 me)
    {
        LightTrap best = null;
        float bestScore = 9999f;
        foreach (LightTrap t in LightTrap.all)
        {
            if (t.lit) continue;
            Vector3 tp = Flat(t.transform.position);
            Monster m = NearestMonster(tp);
            if (m == null) continue;
            float dm = Vector3.Distance(tp, Flat(m.transform.position));
            if (dm > 30f) continue; // монстр ещё далеко от этой ловушки
            float score = dm + Vector3.Distance(me, tp) * 0.5f;
            if (score < bestScore) { bestScore = score; best = t; }
        }
        return best;
    }

    Jip NearestJip(Vector3 p)
    {
        Jip best = null;
        float bestD = 9999f;
        foreach (Jip j in Jip.all)
        {
            float d = Vector3.Distance(p, Flat(j.transform.position));
            if (d < bestD) { bestD = d; best = j; }
        }
        return best;
    }

    Wood NearestGoodWood(Vector3 p)
    {
        Wood best = null;
        float bestD = 9999f;
        foreach (Wood w in Wood.all)
        {
            if (!w.gameObject.activeSelf) continue;
            if (w.cursed) continue; // бот "чувствует" проклятые дрова - не тратит на них время
            if (hands.carried.Contains(w)) continue;
            if (w == skipWood) continue;
            float d = Vector3.Distance(p, Flat(w.transform.position));
            if (d < bestD) { bestD = d; best = w; }
        }
        return best;
    }

    int GoodWoodCount()
    {
        int n = 0;
        foreach (Wood w in Wood.all)
            if (w.gameObject.activeSelf && !(w.isChecked && w.cursed)) n++;
        return n;
    }

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
}
#endif
