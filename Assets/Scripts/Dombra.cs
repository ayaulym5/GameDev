using UnityEngine;

// домбыра. ЛКМ - играешь, ближние монстры убегают
// НО звук слышно далеко, и дальние монстры идут на тебя
public class Dombra : MonoBehaviour
{
    public float radius = 8f;
    public float cooldown = 6f;
    public float scareTime = 3f;
    public AudioClip[] notes;     // можно положить несколько звуков, будет случайный
    public AudioClip brokenClip;  // звук когда домбра уже не работает
    public Light flash;           // вспышка при игре (не обязательно)

    [HideInInspector] public float cd = 0f;

    void Update()
    {
        if (GameManager.instance.gameEnded) return;

        cd -= Time.deltaTime;
        if (flash != null) flash.intensity = Mathf.Lerp(flash.intensity, 0, Time.deltaTime * 4f);

        if (Input.GetMouseButtonDown(0)) Play();
    }

    public void Play()
    {
        if (cd > 0) return;

        if (!GameManager.instance.dombraWorks)
        {
            if (brokenClip != null) AudioSource.PlayClipAtPoint(brokenClip, transform.position);
            GameManager.instance.ShowMessage("Домбыра үні енді көмектеспейді... (домбра больше не помогает)");
            cd = 1f;
            return;
        }

        cd = cooldown;

        if (notes != null && notes.Length > 0)
            AudioSource.PlayClipAtPoint(notes[Random.Range(0, notes.Length)], transform.position);

        if (flash != null) flash.intensity = 4f;

        // копия списка, потому что монстры могут удаляться
        Monster[] list = Monster.all.ToArray();
        for (int i = 0; i < list.Length; i++)
            list[i].HearDombra(transform.position, radius);
    }
}
