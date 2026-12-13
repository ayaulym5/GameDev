using UnityEngine;

// анимация ходьбы кодом: качаем ноги и руки, пока персонаж двигается
// (готовых анимаций у моделей нет, поэтому так. потом можно заменить на Mixamo)
public class ProceduralWalk : MonoBehaviour
{
    public float stepSpeed = 7f;   // как быстро шагает
    public float legAngle = 28f;   // насколько махает ногами
    public float kneeAngle = 35f;  // насколько сгибает колени
    public float armAngle = 22f;   // насколько махает руками
    public bool lowerArms = true;  // модели в Т-позе - опускаем руки вниз вдоль тела

    Animator anim;
    Transform[] bones = new Transform[6]; // 0,1 - бёдра, 2,3 - колени, 4,5 - плечи
    Quaternion[] startRot = new Quaternion[6];
    Vector3 lastPos;
    float phase = 0f;
    float amount = 0f; // 0 - стоит, 1 - идёт

    void Start()
    {
        anim = GetComponentInChildren<Animator>();
        if (anim == null || !anim.isHuman)
        {
            enabled = false;
            return;
        }

        bones[0] = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        bones[1] = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        bones[2] = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        bones[3] = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        bones[4] = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        bones[5] = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);

        if (lowerArms) LowerArms(anim, transform);

        for (int i = 0; i < bones.Length; i++)
            if (bones[i] != null) startRot[i] = bones[i].localRotation;

        lastPos = transform.position;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;

        // скорость считаем сами по тому, насколько сдвинулись
        Vector3 d = transform.position - lastPos;
        d.y = 0;
        float speed = d.magnitude / dt;
        lastPos = transform.position;

        amount = Mathf.Lerp(amount, Mathf.Clamp01(speed / 2.5f), dt * 8f);
        phase += dt * stepSpeed * Mathf.Clamp(speed / 3f, 0.6f, 1.6f);

        float s = Mathf.Sin(phase) * amount;
        Vector3 side = transform.right;

        // сначала возвращаем позу как была, потом поворачиваем
        for (int i = 0; i < bones.Length; i++)
            if (bones[i] != null) bones[i].localRotation = startRot[i];

        Turn(0, side, -s * legAngle);
        Turn(1, side, s * legAngle);
        // колено гнётся только назад
        Turn(2, side, Mathf.Max(0, s) * kneeAngle);
        Turn(3, side, Mathf.Max(0, -s) * kneeAngle);
        // руки в противофазе с ногами
        Turn(4, side, s * armAngle);
        Turn(5, side, -s * armAngle);

    }

    // опустить обе руки (static - чтобы можно было вызвать и из редактора)
    public static void LowerArms(Animator a, Transform root)
    {
        LowerArm(a.GetBoneTransform(HumanBodyBones.LeftUpperArm), a.GetBoneTransform(HumanBodyBones.LeftLowerArm), root);
        LowerArm(a.GetBoneTransform(HumanBodyBones.RightUpperArm), a.GetBoneTransform(HumanBodyBones.RightLowerArm), root);
    }

    // поворачиваем плечо так, чтобы рука смотрела вниз (немного в сторону)
    static void LowerArm(Transform upper, Transform lower, Transform root)
    {
        if (upper == null || lower == null) return;
        Vector3 dir = (lower.position - upper.position).normalized;
        if (Vector3.Dot(dir, Vector3.down) > 0.9f) return; // уже опущена

        float side = Vector3.Dot(dir, root.right) > 0 ? 1f : -1f;
        Vector3 target = (Vector3.down * 0.94f + root.right * side * 0.34f).normalized;
        upper.rotation = Quaternion.FromToRotation(dir, target) * upper.rotation;
    }

    void Turn(int i, Vector3 axis, float angle)
    {
        if (bones[i] != null) bones[i].Rotate(axis, angle, Space.World);
    }
}
