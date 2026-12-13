using UnityEngine;

// Костёр (ошақ) - главное что надо защищать до рассвета
// чем больше огонь тем он ярче, но и монстры бегут к нему быстрее
public class Fire : MonoBehaviour
{
    public float fuel = 70f;        // сколько топлива сейчас
    public float maxFuel = 100f;
    public float burnSpeed = 1.2f;  // сколько сгорает за секунду
    public Light fireLight;
    public Transform flame;         // шарик огня, меняем его размер
    public AudioSource fireSound;   // треск костра (если есть)

    [HideInInspector] public bool golden = false; // золотое пламя на рассвете

    void Update()
    {
        if (GameManager.instance.gameEnded)
        {
            UpdateLook();
            return;
        }

        float speed = burnSpeed;
        // в последнюю минуту огонь гаснет в 3 раза быстрее
        if (GameManager.instance.phase == GameManager.Phase.Final)
            speed = burnSpeed * 1.5f;

        fuel -= speed * Time.deltaTime;
        if (fuel < 0) fuel = 0;

        UpdateLook();

        if (fuel <= 0)
            GameManager.instance.Lose();
    }

    void UpdateLook()
    {
        if (fireLight == null || flame == null) return;

        if (golden)
        {
            fireLight.color = new Color(1f, 0.8f, 0.3f);
            fireLight.intensity = 6f;
            fireLight.range = 40f;
            flame.localScale = Vector3.one * 2.5f;
            return;
        }

        float k = fuel / maxFuel;
        // немного рандома чтобы огонь мерцал
        fireLight.intensity = 0.5f + k * 3f + Random.Range(-0.15f, 0.15f);
        fireLight.range = 4f + k * 16f;
        flame.localScale = Vector3.one * (0.3f + k * 1.5f + Random.Range(-0.05f, 0.05f));

        if (fireSound != null) fireSound.volume = 0.2f + k * 0.8f;
    }

    public void AddFuel(float amount)
    {
        fuel += amount;
        if (fuel > maxFuel) fuel = maxFuel;
        if (fuel < 0) fuel = 0;
    }

    // от 0 до 1, монстры смотрят на это
    public float Brightness()
    {
        return fuel / maxFuel;
    }
}
