using UnityEngine;
using System.Collections;

/// <summary>
/// Proceduralny stick figure zbudowany z prymitywów Unity.
/// Animacje: Idle (kołysanie), Hit (zamach), Miss (drżenie), Win (podskoki), Lose (klęknięcie).
/// Nie wymaga Animatora ani zewnętrznych modeli.
/// </summary>
public class CharacterAnimator : MonoBehaviour
{
    [Header("Wygląd")]
    public Color bodyColor = new Color(0.96f, 0.44f, 0.71f);
    public bool facingRight = true;

    // Części ciała
    Transform root_hips, torso, head;
    Transform armL, armR, forearmL, forearmR;
    Transform legL, legR, shinL, shinR;
    Transform weapon;

    enum State { Idle, Hit, Miss, Win, Lose }
    State state = State.Idle;
    Coroutine activeAnim;
    float idleTimer = 0f;

    void Start()
    {
        BuildCharacter();
    }

    // ─────────────────────────────────────────────
    // BUDOWA POSTACI
    // ─────────────────────────────────────────────

    void BuildCharacter()
    {
        root_hips = new GameObject("Hips").transform;
        root_hips.SetParent(transform);
        root_hips.localPosition = Vector3.zero;

        torso    = Part("Torso",    root_hips, new Vector3(0, 0.55f, 0),  new Vector3(0.26f, 0.48f, 0.16f));
        head     = Part("Head",     torso,     new Vector3(0, 0.50f, 0),  new Vector3(0.30f, 0.30f, 0.24f), PrimitiveType.Sphere);

        armL     = Part("ArmL",     torso,     new Vector3(-0.26f, 0.18f, 0), new Vector3(0.09f, 0.33f, 0.09f));
        armR     = Part("ArmR",     torso,     new Vector3( 0.26f, 0.18f, 0), new Vector3(0.09f, 0.33f, 0.09f));
        forearmL = Part("ForeL",    armL,      new Vector3(0, -0.30f, 0),     new Vector3(0.07f, 0.28f, 0.07f));
        forearmR = Part("ForeR",    armR,      new Vector3(0, -0.30f, 0),     new Vector3(0.07f, 0.28f, 0.07f));

        legL     = Part("LegL",     root_hips, new Vector3(-0.11f, -0.30f, 0), new Vector3(0.11f, 0.35f, 0.11f));
        legR     = Part("LegR",     root_hips, new Vector3( 0.11f, -0.30f, 0), new Vector3(0.11f, 0.35f, 0.11f));
        shinL    = Part("ShinL",    legL,      new Vector3(0, -0.32f, 0),      new Vector3(0.08f, 0.32f, 0.08f));
        shinR    = Part("ShinR",    legR,      new Vector3(0, -0.32f, 0),      new Vector3(0.08f, 0.32f, 0.08f));

        // Neonowa broń w prawej ręce
        weapon = Part("Weapon", forearmR,
            new Vector3(0, -0.30f, 0),
            new Vector3(0.045f, 0.50f, 0.045f),
            PrimitiveType.Cylinder,
            new Color(0.2f, 1f, 0.8f));

        if (!facingRight)
            transform.localScale = new Vector3(-1f, 1f, 1f);
    }

    Transform Part(string name, Transform parent, Vector3 lpos, Vector3 lscale,
        PrimitiveType shape = PrimitiveType.Cube, Color? overrideCol = null)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent);
        go.transform.localPosition = lpos;
        go.transform.localScale = lscale;

        Color c = overrideCol ?? bodyColor;
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(sh);
        mat.color = c;
        mat.SetColor("_EmissionColor", c * 0.35f);
        mat.EnableKeyword("_EMISSION");
        go.GetComponent<Renderer>().material = mat;

        return go.transform;
    }

    // ─────────────────────────────────────────────
    // IDLE
    // ─────────────────────────────────────────────

    void Update()
    {
        if (state == State.Idle) DoIdle();
    }

    void DoIdle()
    {
        idleTimer += Time.deltaTime;
        float s  = Mathf.Sin(idleTimer * 1.8f);
        float s2 = Mathf.Sin(idleTimer * 1.8f + Mathf.PI);

        if (torso)   torso.localRotation   = Quaternion.Euler(s * 2f, 0, s * 1.2f);
        if (head)    head.localPosition    = new Vector3(0, 0.50f + Mathf.Abs(s) * 0.015f, 0);
        if (armL)    armL.localRotation    = Quaternion.Euler(s  * 7f, 0, -14f);
        if (armR)    armR.localRotation    = Quaternion.Euler(s2 * 7f, 0,  14f);
        if (legL)    legL.localRotation    = Quaternion.Euler(s  * 4f, 0, -3f);
        if (legR)    legR.localRotation    = Quaternion.Euler(s2 * 4f, 0,  3f);
    }

    // ─────────────────────────────────────────────
    // ANIMACJE PUBLICZNE
    // ─────────────────────────────────────────────

    public void PlayHit()
    {
        if (activeAnim != null) StopCoroutine(activeAnim);
        activeAnim = StartCoroutine(HitAnim());
    }

    public void PlayMiss()
    {
        if (activeAnim != null) StopCoroutine(activeAnim);
        activeAnim = StartCoroutine(MissAnim());
    }

    public void PlayWin()
    {
        if (activeAnim != null) StopCoroutine(activeAnim);
        activeAnim = StartCoroutine(WinAnim());
    }

    public void PlayLose()
    {
        if (activeAnim != null) StopCoroutine(activeAnim);
        activeAnim = StartCoroutine(LoseAnim());
    }

    // ─────────────────────────────────────────────
    // COROUTINES
    // ─────────────────────────────────────────────

    IEnumerator HitAnim()
    {
        state = State.Hit;
        float dur = 0.10f;

        // Zamach bronią do przodu
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float p = t / dur;
            if (armR)  armR.localRotation  = Quaternion.Euler(Mathf.Lerp(0, -65f, p), 0, 14f);
            if (torso) torso.localRotation = Quaternion.Euler(0, Mathf.Lerp(0, facingRight ? -18f : 18f, p), 0);
            yield return null;
        }

        // Powrót
        t = 0f; dur = 0.15f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float p = t / dur;
            if (armR)  armR.localRotation  = Quaternion.Euler(Mathf.Lerp(-65f, 0, p), 0, 14f);
            if (torso) torso.localRotation = Quaternion.identity;
            yield return null;
        }

        state = State.Idle;
    }

    IEnumerator MissAnim()
    {
        state = State.Miss;

        // Szybkie drżenie
        Vector3 basePos = root_hips.localPosition;
        for (int i = 0; i < 6; i++)
        {
            root_hips.localPosition = basePos + new Vector3(Random.Range(-0.05f, 0.05f), 0, 0);
            yield return new WaitForSeconds(0.035f);
        }
        root_hips.localPosition = basePos;

        // Głowa opada
        float t = 0f;
        while (t < 0.12f)
        {
            t += Time.deltaTime;
            if (head) head.localRotation = Quaternion.Euler(Mathf.Lerp(0, 22f, t / 0.12f), 0, 0);
            yield return null;
        }
        yield return new WaitForSeconds(0.08f);
        t = 0f;
        while (t < 0.12f)
        {
            t += Time.deltaTime;
            if (head) head.localRotation = Quaternion.Euler(Mathf.Lerp(22f, 0, t / 0.12f), 0, 0);
            yield return null;
        }
        if (head) head.localRotation = Quaternion.identity;

        state = State.Idle;
    }

    IEnumerator WinAnim()
    {
        state = State.Win;

        for (int jump = 0; jump < 3; jump++)
        {
            float t = 0f; float dur = 0.28f;
            Vector3 basePos = root_hips.localPosition;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = Mathf.Sin(t / dur * Mathf.PI);
                root_hips.localPosition = basePos + Vector3.up * p * 0.28f;
                if (armL) armL.localRotation = Quaternion.Euler(Mathf.Lerp(0, -145f, p), 0, -18f);
                if (armR) armR.localRotation = Quaternion.Euler(Mathf.Lerp(0, -145f, p), 0,  18f);
                yield return null;
            }
            root_hips.localPosition = basePos;
        }

        ResetPose();
        state = State.Idle;
    }

    IEnumerator LoseAnim()
    {
        state = State.Lose;

        float t = 0f; float dur = 0.5f;
        Vector3 basePos = root_hips.localPosition;

        while (t < dur)
        {
            t += Time.deltaTime;
            float p = t / dur;
            root_hips.localPosition = Vector3.Lerp(basePos, basePos - Vector3.up * 0.38f, p);
            if (legL)  legL.localRotation  = Quaternion.Euler(Mathf.Lerp(0, 75f, p), 0, -3f);
            if (legR)  legR.localRotation  = Quaternion.Euler(Mathf.Lerp(0, 75f, p), 0,  3f);
            if (torso) torso.localRotation = Quaternion.Euler(Mathf.Lerp(0, 28f, p), 0, 0);
            if (armL)  armL.localRotation  = Quaternion.Euler(Mathf.Lerp(0, 38f, p), 0, -14f);
            if (armR)  armR.localRotation  = Quaternion.Euler(Mathf.Lerp(0, 38f, p), 0,  14f);
            yield return null;
        }

        yield return new WaitForSeconds(1.8f);

        // Reset do Idle
        t = 0f; dur = 0.3f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float p = t / dur;
            root_hips.localPosition = Vector3.Lerp(root_hips.localPosition, basePos, p);
            yield return null;
        }
        root_hips.localPosition = basePos;
        ResetPose();
        state = State.Idle;
    }

    void ResetPose()
    {
        if (torso)    torso.localRotation    = Quaternion.identity;
        if (head)     head.localRotation     = Quaternion.identity;
        if (armL)     armL.localRotation     = Quaternion.identity;
        if (armR)     armR.localRotation     = Quaternion.identity;
        if (forearmL) forearmL.localRotation = Quaternion.identity;
        if (forearmR) forearmR.localRotation = Quaternion.identity;
        if (legL)     legL.localRotation     = Quaternion.identity;
        if (legR)     legR.localRotation     = Quaternion.identity;
        if (shinL)    shinL.localRotation    = Quaternion.identity;
        if (shinR)    shinR.localRotation    = Quaternion.identity;
    }
}
