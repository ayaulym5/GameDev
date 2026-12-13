using UnityEngine;
using UnityEngine.SceneManagement;

// главный скрипт: волны, таймер, финальная минута, концовки, весь интерфейс (OnGUI)
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public enum Phase { Intro, Wave, Break, Final, Win, Lose }
    public Phase phase = Phase.Intro;

    [Header("Время")]
    public float introTime = 20f;
    public float waveTime = 45f;
    public float breakTime = 15f;
    public float finalTime = 60f;
    public int maxWaves = 3;
    public int[] monstersPerWave = { 3, 5, 8 };

    [Header("Монстры и предметы")]
    // модели существ по волнам (если пусто - чёрные капсулы)
    public GameObject[] wave1Models;  // Шұлмыс
    public GameObject[] wave2Models;  // Шұлмыс, Албасты
    public GameObject[] wave3Models;  // Албасты, Жезтырнақ, Мыстан кемпір
    public GameObject eliteModel;     // Жалмауыз кемпір - выходит в начале 3 волны
    public GameObject bossPrefab;     // Қара көлеңке
    public GameObject woodModel;      // вязанка дров
    public float modelYaw = 180f;     // модели существ из блендера смотрят назад - разворачиваем
    public float spawnRadius = 45f;
    public int startWood = 10;
    public int woodEachBreak = 7;
    public float cursedChance = 0.3f;

    [Header("Свет")]
    public Light moonLight;

    [Header("Звуки (не обязательно)")]
    public AudioClip waveClip;
    public AudioClip bossClip;
    public AudioClip dawnClip;
    public AudioClip whisperClip;
    public AudioSource nightMusic;

    [HideInInspector] public int wave = 0;
    [HideInInspector] public float timer;
    [HideInInspector] public bool gameEnded = false;
    [HideInInspector] public bool dombraWorks = true;
    [HideInInspector] public Note openNote = null;
    AudioClip screamClip;

    Fire fire;
    PlayerHealth hp;
    PlayerHands hands;
    Dombra dombra;
    Camera cam;

    float spawnTimer;
    int spawned;
    float woodTimer;
    float endTimer;
    bool whisperPlayed;
    string message = "";
    float messageTimer;

    // для рассвета запоминаем как было ночью
    Color nightAmbient;
    float nightFog;
    Quaternion nightMoonRot;
    Color nightBg;

    // история в начале
    string[] introLines =
    {
        "Сен ауылыңа оралдың. Бірақ ауыл бос...\n(Ты вернулся в родной аул. Но он пуст...)",
        "Тек ошақта соңғы от әлі жанып тұр.\n(Только в очаге ещё горит последний огонь.)",
        "Түн түскенде көлеңкелер келеді. От оларды тоқтатады... және шақырады.\n(Ночью приходят тени. Огонь отгоняет их... и притягивает.)",
        "Таң атқанша отты сақта.\n(Сохрани огонь до рассвета.)"
    };

    void Awake()
    {
        instance = this;
        Monster.footprints = 0;
        Note.readCount = 0;
    }

    // если звуки не положили в инспекторе - делаем свои из кода
    void MakeSounds()
    {
        if (waveClip == null) waveClip = SoundMaker.Boom(45f, 1.5f);
        if (bossClip == null) bossClip = SoundMaker.Boom(30f, 3f);
        if (dawnClip == null) dawnClip = SoundMaker.Dawn();
        if (whisperClip == null) whisperClip = SoundMaker.Whisper();
        screamClip = SoundMaker.Scream();

        if (nightMusic != null && nightMusic.clip == null)
        {
            nightMusic.clip = SoundMaker.Drone();
            nightMusic.loop = true;
            nightMusic.Play();
        }
        if (fire.fireSound != null && fire.fireSound.clip == null)
        {
            fire.fireSound.clip = SoundMaker.Crackle();
            fire.fireSound.loop = true;
            fire.fireSound.Play();
        }
        if (dombra.notes == null || dombra.notes.Length == 0)
            dombra.notes = new AudioClip[] { SoundMaker.Dombra(147f, 196f), SoundMaker.Dombra(165f, 220f), SoundMaker.Dombra(131f, 196f) };
        if (dombra.brokenClip == null) dombra.brokenClip = SoundMaker.BrokenString();

        AudioClip pick = SoundMaker.Pickup();
        if (hands.pickupClip == null) hands.pickupClip = pick;
        if (hands.feedClip == null) hands.feedClip = SoundMaker.Boom(80f, 0.6f);
        if (hands.badClip == null) hands.badClip = SoundMaker.Whisper();
        if (hands.tumarClip == null) hands.tumarClip = SoundMaker.Dombra(294f, 392f);
        if (hp.hurtClip == null) hp.hurtClip = SoundMaker.Boom(60f, 0.3f);

        for (int i = 0; i < LightTrap.all.Count; i++)
        {
            if (LightTrap.all[i].igniteClip == null) LightTrap.all[i].igniteClip = SoundMaker.Boom(100f, 0.5f);
            if (LightTrap.all[i].catchClip == null) LightTrap.all[i].catchClip = screamClip;
        }
    }

    public void OpenNote(Note n)
    {
        openNote = n;
    }

    void Start()
    {
        // баланс (после тестов): меньше монстров в 3-й волне, больше дров
        monstersPerWave = new int[] { 3, 4, 6 };
        woodEachBreak = 10;

        fire = FindAnyObjectByType<Fire>();
        hp = FindAnyObjectByType<PlayerHealth>();
        hands = FindAnyObjectByType<PlayerHands>();
        dombra = FindAnyObjectByType<Dombra>();
        cam = Camera.main;

        nightAmbient = RenderSettings.ambientLight;
        nightFog = RenderSettings.fogDensity;
        if (moonLight != null) nightMoonRot = moonLight.transform.rotation;
        if (cam != null) nightBg = cam.backgroundColor;

        MakeSounds();

        phase = Phase.Intro;
        timer = introTime;

        for (int i = 0; i < startWood; i++) SpawnWood();
        for (int i = 0; i < 3; i++) SpawnJip();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R) && gameEnded)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        messageTimer -= Time.deltaTime;

        // отошёл от записки - она закрывается
        if (openNote != null && Vector3.Distance(openNote.transform.position, hp.transform.position) > 3f)
            openNote = null;
        if (gameEnded) openNote = null;

        if (phase == Phase.Intro)
        {
            timer -= Time.deltaTime;
            if (timer <= 0) StartWave();
        }
        else if (phase == Phase.Wave)
        {
            timer -= Time.deltaTime;

            // монстры появляются по одному в первые 70% волны
            int count = monstersPerWave[Mathf.Min(wave - 1, monstersPerWave.Length - 1)];
            spawnTimer -= Time.deltaTime;
            if (spawned < count && spawnTimer <= 0)
            {
                SpawnMonster(false);
                spawned++;
                spawnTimer = waveTime * 0.7f / count;
            }

            // иногда появляются новые дрова
            woodTimer -= Time.deltaTime;
            if (woodTimer <= 0)
            {
                SpawnWood();
                woodTimer = 5f;
            }

            if (timer <= 0)
            {
                if (wave >= maxWaves) StartFinal();
                else
                {
                    phase = Phase.Break;
                    timer = breakTime;
                    ClearMonsters(); // в затишье тени отступают
                    ShowMessage("Тыныштық... (затишье) Жина отын!", 4f);
                    for (int i = 0; i < woodEachBreak; i++) SpawnWood();
                    SpawnJip();
                    SpawnJip();
                }
            }
        }
        else if (phase == Phase.Break)
        {
            timer -= Time.deltaTime;
            if (timer <= 0) StartWave();
        }
        else if (phase == Phase.Final)
        {
            timer -= Time.deltaTime;

            if (timer <= 10f && dombraWorks)
            {
                dombraWorks = false;
                ShowMessage("Домбыраның ішегі үзілді! Тек отты қорға!\n(Струна домбры порвалась! Только защищай огонь!)", 5f);
            }

            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0)
            {
                SpawnMonster(false);
                spawnTimer = 14f;
            }

            woodTimer -= Time.deltaTime;
            if (woodTimer <= 0)
            {
                SpawnWood();
                SpawnWood();
                woodTimer = 6f;
            }

            if (timer <= 0) Win();
        }
        else if (phase == Phase.Win)
        {
            endTimer += Time.deltaTime;
            float k = Mathf.Clamp01(endTimer / 4f);
            // ночь -> утро
            RenderSettings.ambientLight = Color.Lerp(nightAmbient, new Color(0.6f, 0.55f, 0.5f), k);
            RenderSettings.fogDensity = Mathf.Lerp(nightFog, 0.005f, k);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(1f, 0.75f, 0.5f), k);
            if (moonLight != null)
            {
                moonLight.color = Color.Lerp(moonLight.color, new Color(1f, 0.85f, 0.6f), k);
                moonLight.intensity = Mathf.Lerp(0.1f, 1.3f, k);
                moonLight.transform.rotation = Quaternion.Slerp(nightMoonRot, Quaternion.Euler(15f, -40f, 0), k);
            }
            if (cam != null) cam.backgroundColor = Color.Lerp(nightBg, new Color(1f, 0.65f, 0.4f), k);
            if (nightMusic != null) nightMusic.volume = Mathf.Lerp(nightMusic.volume, 0, k);
        }
        else if (phase == Phase.Lose)
        {
            endTimer += Time.deltaTime;
            if (endTimer > 3f && !whisperPlayed)
            {
                whisperPlayed = true;
                if (whisperClip != null) AudioSource.PlayClipAtPoint(whisperClip, cam.transform.position);
            }
        }
    }

    void StartWave()
    {
        wave++;
        phase = Phase.Wave;
        timer = waveTime;
        spawned = 0;
        spawnTimer = 0;
        woodTimer = 8f;
        ShowMessage(wave + "-толқын! (волна " + wave + ")", 3f);
        PlaySound(waveClip);

        // в 3 волне приходит Жалмауыз кемпір
        if (wave == 3 && eliteModel != null)
        {
            Spawn(eliteModel, false, true);
            ShowMessage("3-толқын! Жалмауыз кемпір келді!\n(Пришла семиглавая Жалмауыз!)", 4f);
        }
    }

    // все обычные монстры сгорают и оставляют следы (босс остаётся)
    void ClearMonsters()
    {
        Monster[] list = Monster.all.ToArray();
        for (int i = 0; i < list.Length; i++)
            if (!list[i].isBoss) list[i].Burn();
    }

    void StartFinal()
    {
        ClearMonsters();
        phase = Phase.Final;
        timer = finalTime;
        spawnTimer = 14f;
        woodTimer = 0;
        hands.maxWood = 5; // в финале можно нести больше дров
        SpawnMonster(true);
        PlaySound(bossClip);
        ShowMessage("Қара көлеңке келді!", 4f);
    }

    void Win()
    {
        phase = Phase.Win;
        gameEnded = true;
        endTimer = 0;
        fire.golden = true;
        PlaySound(dawnClip);

        // все монстры в пепел
        Monster[] list = Monster.all.ToArray();
        for (int i = 0; i < list.Length; i++) list[i].Burn();
    }

    public void Lose()
    {
        if (gameEnded) return;
        phase = Phase.Lose;
        gameEnded = true;
        endTimer = 0;

        // герой превращается в тень
        Renderer[] rs = hp.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < rs.Length; i++) rs[i].material.color = Color.black;
        if (nightMusic != null) nightMusic.Stop();
    }

    public void ShowMessage(string text, float time = 3f)
    {
        message = text;
        messageTimer = time;
    }

    void PlaySound(AudioClip c)
    {
        if (c != null && cam != null) AudioSource.PlayClipAtPoint(c, cam.transform.position);
    }

    public Monster SpawnMonster(bool boss)
    {
        if (boss) return Spawn(bossPrefab, true, false);
        return Spawn(PickModel(), false, false);
    }

    // случайная модель для текущей волны
    GameObject PickModel()
    {
        GameObject[] list = wave1Models;
        if (wave == 2) list = wave2Models;
        if (wave >= 3) list = wave3Models;
        if (list == null || list.Length == 0) return null;
        return list[Random.Range(0, list.Length)];
    }

    Monster Spawn(GameObject model, bool boss, bool elite)
    {
        float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        Vector3 pos = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * spawnRadius;

        GameObject m;
        bool isCapsule = false;
        if (model != null)
        {
            // пустой объект + модель внутри, скрипт Monster висит на пустом
            m = new GameObject(model.name);
            m.transform.position = pos;
            GameObject body = Instantiate(model, m.transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.Euler(0, modelYaw, 0);
            m.AddComponent<ProceduralWalk>();
        }
        else
        {
            m = MakeMonster(boss);
            pos.y = m.transform.localScale.y; // капсула высотой 2, центр посередине
            m.transform.position = pos;
            isCapsule = true;
        }

        Monster mon = m.AddComponent<Monster>();
        mon.bob = isCapsule;
        mon.screamClip = screamClip;
        if (boss)
        {
            mon.isBoss = true;
            mon.speed = 1.2f;
            mon.fireDamage = 5f;
            mon.playerDamage = 18f;
            mon.fireReach = 4.5f; // он огромный
            mon.hitReach = 3f;
        }
        if (elite)
        {
            mon.speed = 1.7f;
            mon.fireDamage = 10f;
            mon.playerDamage = 14f;
            mon.fireReach = 3.5f;
            mon.hitReach = 2.2f;
        }
        return mon;
    }

    // временный монстр из капсулы, потом заменим на модель
    GameObject MakeMonster(bool boss)
    {
        GameObject m = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(m.GetComponent<Collider>());
        m.name = boss ? "Қара көлеңке" : "Көлеңке";
        m.GetComponent<Renderer>().material.color = new Color(0.02f, 0.02f, 0.03f);

        Material eyeMat = new Material(Shader.Find("Standard"));
        eyeMat.color = Color.red;
        eyeMat.EnableKeyword("_EMISSION");
        eyeMat.SetColor("_EmissionColor", Color.red * 3f);
        for (int i = 0; i < 2; i++)
        {
            GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(m.transform);
            eye.transform.localPosition = new Vector3(i == 0 ? -0.18f : 0.18f, 0.55f, 0.42f);
            eye.transform.localScale = Vector3.one * 0.15f;
            eye.GetComponent<Renderer>().material = eyeMat;
        }

        if (boss) m.transform.localScale = new Vector3(2f, 2.5f, 2f);
        return m;
    }

    void SpawnWood()
    {
        Wood.Create(RandomPoint(4f, 14f), Random.value < cursedChance, woodModel);
    }

    void SpawnJip()
    {
        Jip.Create(RandomPoint(5f, 14f));
    }

    Vector3 RandomPoint(float minR, float maxR)
    {
        float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float r = Random.Range(minR, maxR);
        return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
    }

    // ====================== ИНТЕРФЕЙС ======================
    void OnGUI()
    {
        GUIStyle big = new GUIStyle(GUI.skin.label);
        big.fontSize = 28;
        big.alignment = TextAnchor.MiddleCenter;
        big.normal.textColor = Color.white;
        big.wordWrap = true;

        GUIStyle small = new GUIStyle(GUI.skin.label);
        small.fontSize = 18;
        small.normal.textColor = Color.white;

        float w = Screen.width;
        float h = Screen.height;

        // красная вспышка при уроне
        if (hp != null && hp.hurtFlash > 0 && !gameEnded)
        {
            GUI.color = new Color(1, 0, 0, 0.25f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        if (phase == Phase.Win) { DrawWin(big, w, h); return; }
        if (phase == Phase.Lose) { DrawLose(big, w, h); return; }

        // сверху: фаза и таймер
        string top = "";
        if (phase == Phase.Intro) top = "Түн түсуде... " + Mathf.CeilToInt(timer);
        if (phase == Phase.Wave) top = wave + "-толқын   " + TimeText(timer);
        if (phase == Phase.Break) top = "Тыныштық   " + TimeText(timer);
        if (phase == Phase.Final) top = "Таң атуына " + Mathf.CeilToInt(timer) + " секунд қалды";
        if (phase == Phase.Final) big.normal.textColor = new Color(1f, 0.7f, 0.3f);
        GUI.Label(new Rect(0, 10, w, 50), top, big);
        big.normal.textColor = Color.white;

        // полоски огня и здоровья
        Bar(20, 20, 250, 22, fire.fuel / fire.maxFuel, new Color(1f, 0.5f, 0.1f), "От");
        Bar(20, 50, 250, 22, hp.hp / hp.maxHp, new Color(0.8f, 0.1f, 0.1f), "Жан");

        string dombraText = dombraWorks ? (dombra.cd > 0 ? Mathf.CeilToInt(dombra.cd) + " c" : "дайын") : "үзілді";
        GUI.Label(new Rect(20, 80, 400, 25), "Отын: " + hands.carried.Count + "/" + hands.maxWood, small);
        GUI.Label(new Rect(20, 105, 400, 25), "Жіп: " + hands.jip + "  (T — тұмар, " + hands.jipForTumar + " жіп)", small);
        GUI.Label(new Rect(20, 130, 400, 25), "Домбыра (ЛКМ): " + dombraText, small);
        GUI.Label(new Rect(20, 155, 400, 25), "Жазбалар: " + Note.readCount + "/" + Note.texts.Length, small);

        // открытая записка
        if (openNote != null)
        {
            GUI.color = new Color(0.15f, 0.1f, 0.05f, 0.9f);
            GUI.DrawTexture(new Rect(w * 0.2f, h * 0.15f, w * 0.6f, h * 0.6f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUIStyle paper = new GUIStyle(big);
            paper.fontSize = 22;
            paper.alignment = TextAnchor.UpperLeft;
            paper.normal.textColor = new Color(0.95f, 0.85f, 0.65f);
            GUI.Label(new Rect(w * 0.23f, h * 0.18f, w * 0.54f, 40), Note.titles[openNote.id], big);
            GUI.Label(new Rect(w * 0.23f, h * 0.27f, w * 0.54f, h * 0.45f), Note.texts[openNote.id], paper);
        }

        // история в начале
        if (phase == Phase.Intro)
        {
            int line = (int)((introTime - timer) / (introTime / introLines.Length));
            line = Mathf.Clamp(line, 0, introLines.Length - 1);
            GUI.Label(new Rect(w * 0.1f, h * 0.3f, w * 0.8f, 150), introLines[line], big);
            GUI.Label(new Rect(20, h - 60, w, 30), "WASD — жүру, Shift — жүгіру, E — алу/салу, Q — тексеру, T — тұмар, ЛКМ — домбыра", small);
        }

        // подсказка
        if (hands.hint != "")
        {
            GUIStyle hs = new GUIStyle(small);
            hs.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(0, h - 120, w, 30), hands.hint, hs);
        }

        // прогресс проверки дров
        if (hands.checkProgress > 0)
            Bar(w / 2 - 100, h - 90, 200, 14, hands.checkProgress, new Color(0.6f, 0.6f, 1f), "");

        // сообщение
        if (messageTimer > 0)
            GUI.Label(new Rect(w * 0.1f, h * 0.6f, w * 0.8f, 100), message, big);
    }

    void DrawWin(GUIStyle big, float w, float h)
    {
        if (endTimer > 2f)
        {
            GUI.Label(new Rect(0, h * 0.15f, w, 50), "Таң атты", big);
            GUI.Label(new Rect(0, h * 0.25f, w, 80), "«Соңғы от сөнбеді. Ауыл аман қалды».\n(Последний огонь не погас. Аул был спасён.)", big);
        }
        if (endTimer > 7f)
        {
            string footText = "Көлеңкелер жоғалған жерде... адам іздері қалды.\n(Там, где исчезли тени... остались человеческие следы.)";
            GUI.Label(new Rect(w * 0.1f, h * 0.5f, w * 0.8f, 100), footText, big);
        }
        if (endTimer > 11f)
        {
            GUI.Label(new Rect(w * 0.1f, h * 0.62f, w * 0.8f, 80), "Олар бір кезде осы ауылдың тұрғындары болған.\n(Когда-то они были жителями этого аула.)", big);
        }
        if (endTimer > 15f)
        {
            // затемнение и THE END
            float a = Mathf.Clamp01((endTimer - 15f) / 2f);
            GUI.color = new Color(0, 0, 0, a);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
            big.fontSize = 60;
            GUI.Label(new Rect(0, h * 0.4f, w, 100), "THE END", big);
            big.fontSize = 20;
            GUI.Label(new Rect(0, h * 0.8f, w, 40), "R — қайта бастау (заново)", big);
        }
    }

    void DrawLose(GUIStyle big, float w, float h)
    {
        // экран медленно темнеет
        float a = Mathf.Clamp01(endTimer / 4f);
        GUI.color = new Color(0, 0, 0, a);
        GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (endTimer > 3f)
        {
            big.normal.textColor = new Color(0.7f, 0.7f, 0.8f);
            GUI.Label(new Rect(0, h * 0.35f, w, 80), "«Енді сен де бізбен қаласың…»\n(Теперь ты тоже останешься с нами…)", big);
        }
        if (endTimer > 7f)
        {
            big.normal.textColor = new Color(0.8f, 0.1f, 0.1f);
            big.fontSize = 50;
            GUI.Label(new Rect(0, h * 0.55f, w, 80), "GAME OVER — Мәңгі түн", big);
            big.fontSize = 20;
            big.normal.textColor = Color.white;
            GUI.Label(new Rect(0, h * 0.8f, w, 40), "R — қайта бастау (заново)", big);
        }
    }

    void Bar(float x, float y, float width, float height, float k, Color c, string label)
    {
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
        GUI.color = c;
        GUI.DrawTexture(new Rect(x + 2, y + 2, (width - 4) * Mathf.Clamp01(k), height - 4), Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (label != "") GUI.Label(new Rect(x + 6, y, width, height), label);
    }

    string TimeText(float t)
    {
        int s = Mathf.CeilToInt(t);
        return (s / 60) + ":" + (s % 60).ToString("00");
    }
}
