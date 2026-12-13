using UnityEngine;

// здоровье героя. рядом с костром греется и лечится
public class PlayerHealth : MonoBehaviour
{
    public float hp = 100f;
    public float maxHp = 100f;
    public float healNearFire = 5f;
    public AudioClip hurtClip;

    [HideInInspector] public float hurtFlash = 0f; // для красной вспышки на экране

    Fire fire;
    float hurtSoundTimer = 0f;

    void Start()
    {
        fire = FindAnyObjectByType<Fire>();
    }

    void Update()
    {
        if (GameManager.instance.gameEnded) return;

        hurtFlash -= Time.deltaTime;
        hurtSoundTimer -= Time.deltaTime;

        // тепло от огня лечит, если огонь нормальный
        float d = Vector3.Distance(transform.position, fire.transform.position);
        if (d < 4f && fire.fuel > 30f)
        {
            hp += healNearFire * Time.deltaTime;
            if (hp > maxHp) hp = maxHp;
        }
    }

    public void TakeDamage(float dmg)
    {
        if (GameManager.instance.gameEnded) return;

        hp -= dmg;
        hurtFlash = 0.3f;

        if (hurtClip != null && hurtSoundTimer <= 0)
        {
            AudioSource.PlayClipAtPoint(hurtClip, transform.position);
            hurtSoundTimer = 1f;
        }

        if (hp <= 0)
        {
            hp = 0;
            GameManager.instance.Lose();
        }
    }
}
