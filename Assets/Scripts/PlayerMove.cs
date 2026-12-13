using UnityEngine;

// движение героя: WASD + мышь, камера сзади (от третьего лица)
public class PlayerMove : MonoBehaviour
{
    public float speed = 5f;
    public float runSpeed = 8f;
    public float mouseSens = 3f;
    public static bool botControl = false; // автопилот для записи видео
    public Transform camPivot; // пустой объект над головой, в нём камера

    CharacterController cc;
    Animator anim; // если у модели есть аниматор - передаём ему скорость
    PlayerHands hands;
    float pitch = 15f;
    float fallSpeed = 0f;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        hands = GetComponent<PlayerHands>();
        anim = GetComponentInChildren<Animator>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (GameManager.instance.gameEnded)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        if (botControl) return;

        // в браузере Esc отпускает курсор - кликом захватываем обратно
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // поворот мышкой
        float mx = Input.GetAxis("Mouse X") * mouseSens;
        float my = Input.GetAxis("Mouse Y") * mouseSens;
        transform.Rotate(0, mx, 0);
        pitch -= my;
        pitch = Mathf.Clamp(pitch, -10f, 45f);
        if (camPivot != null) camPivot.localEulerAngles = new Vector3(pitch, 0, 0);

        // ходьба
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 move = transform.right * h + transform.forward * v;
        if (move.magnitude > 1) move.Normalize();

        float s = speed;
        if (Input.GetKey(KeyCode.LeftShift)) s = runSpeed;
        // с полными руками дров идём медленнее
        if (hands != null && hands.carried.Count >= hands.maxWood) s *= 0.7f;

        // простая гравитация
        if (cc.isGrounded) fallSpeed = -1f;
        else fallSpeed -= 20f * Time.deltaTime;

        cc.Move((move * s + Vector3.up * fallSpeed) * Time.deltaTime);

        // в Animator сделайте параметр float "Speed" (0 - стоит, 5 - идёт, 8 - бежит)
        if (anim != null && anim.runtimeAnimatorController != null) anim.SetFloat("Speed", move.magnitude * s);
    }
}
