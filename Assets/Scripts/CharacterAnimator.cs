using UnityEngine;
using System.Collections;

public class CharacterAnimator : MonoBehaviour
{
    [Header("Wygląd")]
    public Color bodyColor = new Color(0.96f, 0.44f, 0.71f);
    public bool facingRight = true;

    [Header("Skala postaci")]
    [Tooltip("Mnożnik rozmiaru całej postaci (domyślnie 1)")]
    public float characterScale = 1f;

    // Części ciała (JOINTY - puste punkty obrotu, NIE siatki!)
    Transform hips, torso, neck, head;
    Transform shoulderL, forearmL;
    Transform shoulderR, forearmR;
    Transform thighL, shinL;
    Transform thighR, shinR;

    enum State { Idle, Hit, Miss, Win, Lose }
    State state = State.Idle;
    Coroutine activeAnim;
    float idleTimer = 0f;
    Vector3 hipsBase;

    // ─── Wymiary (w jednostkach Unity) ───
    // Postać ma ok 2.2u wzrostu, stopy ~Y=0 względem roota.
    //
    // KLUCZOWA ZASADA:
    // Każda kończyna to: JOINT (pusty obiekt, punkt obrotu = STAW)
    //                    -> "..._Vis" (kapsula/kula, przesunięta tak,
    //                       że jej koniec dotyka stawu rodzica).
    // Dziecko (np. ForearmL) jest umieszczone w lokalnej pozycji
    // odpowiadającej DRUGIEMU końcowi wizuala rodzica - dlatego przy
    // obrocie nic się "nie rozłącza".

    void Start() => BuildCharacter();

    // ═══════════════════════════════════════
    //  BUDOWA
    // ═══════════════════════════════════════
    void BuildCharacter()
    {
        // ── HIPS (biodra) - główny punkt odniesienia ──
        hips = new GameObject("Hips").transform;
        hips.SetParent(transform, false);
        hips.localPosition = new Vector3(0, 0.95f, 0);
        hipsBase = hips.localPosition;

        // mała miseczka biodrowa (czysto wizualne)
        Visual("Pelvis", hips, Vector3.zero,
               new Vector3(0.42f, 0.26f, 0.30f), PrimitiveType.Cube);

        // ── TUŁÓW (rośnie w górę od bioder) ──
        torso = Limb("Torso", hips, Vector3.zero,
                      PrimitiveType.Capsule, length: 0.62f, radius: 0.24f, dirUp: true);

        // ── SZYJA (na szczycie tułowia) ──
        neck = Limb("Neck", torso, new Vector3(0, 0.62f, 0),
                     PrimitiveType.Capsule, length: 0.14f, radius: 0.09f, dirUp: true);

        // ── GŁOWA (na szczycie szyi) ──
        head = Limb("Head", neck, new Vector3(0, 0.14f, 0),
                     PrimitiveType.Sphere, length: 0f, radius: 0.27f, dirUp: true);

        // ── RAMIĘ LEWE (zwisa z barku w dół) ──
        shoulderL = Limb("ShoulderL", torso, new Vector3(-0.30f, 0.52f, 0),
                          PrimitiveType.Capsule, length: 0.36f, radius: 0.085f);
        forearmL = Limb("ForearmL", shoulderL, new Vector3(0, -0.36f, 0),
                          PrimitiveType.Capsule, length: 0.32f, radius: 0.075f);
        var handL = Limb("HandL", forearmL, new Vector3(0, -0.32f, 0),
                          PrimitiveType.Sphere, length: 0f, radius: 0.09f);

        // ── RAMIĘ PRAWE ──
        shoulderR = Limb("ShoulderR", torso, new Vector3(0.30f, 0.52f, 0),
                          PrimitiveType.Capsule, length: 0.36f, radius: 0.085f);
        forearmR = Limb("ForearmR", shoulderR, new Vector3(0, -0.36f, 0),
                          PrimitiveType.Capsule, length: 0.32f, radius: 0.075f);
        var handR = Limb("HandR", forearmR, new Vector3(0, -0.32f, 0),
                          PrimitiveType.Sphere, length: 0f, radius: 0.09f);

        // ── BROŃ (neon, w dłoni prawej) ──
        Visual("Weapon", handR, new Vector3(0, -0.28f, 0),
               new Vector3(0.07f, 0.55f, 0.07f), PrimitiveType.Cylinder,
               new Color(0.2f, 1f, 0.8f));

        // ── NOGA LEWA ──
        thighL = Limb("ThighL", hips, new Vector3(-0.16f, 0, 0),
                       PrimitiveType.Capsule, length: 0.44f, radius: 0.11f);
        shinL = Limb("ShinL", thighL, new Vector3(0, -0.44f, 0),
                       PrimitiveType.Capsule, length: 0.40f, radius: 0.095f);
        Visual("FootL", shinL, new Vector3(0.045f, -0.45f, 0),
               new Vector3(0.26f, 0.10f, 0.18f), PrimitiveType.Cube);

        // ── NOGA PRAWA ──
        thighR = Limb("ThighR", hips, new Vector3(0.16f, 0, 0),
                       PrimitiveType.Capsule, length: 0.44f, radius: 0.11f);
        shinR = Limb("ShinR", thighR, new Vector3(0, -0.44f, 0),
                       PrimitiveType.Capsule, length: 0.40f, radius: 0.095f);
        Visual("FootR", shinR, new Vector3(-0.045f, -0.45f, 0),
               new Vector3(0.26f, 0.10f, 0.18f), PrimitiveType.Cube);

        // Kierunek + skala globalna
        transform.localScale = new Vector3(
            facingRight ? characterScale : -characterScale,
            characterScale, characterScale);
    }

    /// <summary>
    /// Tworzy STAW (joint, pusty obiekt do obracania) jako dziecko parenta
    /// w pozycji jointPos, oraz wizualną kapsułę/kulę pod nim, przesuniętą
    /// tak, że jej "wolny" koniec wskazuje miejsce, gdzie powinno dołączyć
    /// kolejne dziecko (np. przedramię pod ramieniem).
    /// dirUp = true  -> wizual rośnie W GÓRĘ od stawu (tułów, szyja, głowa)
    /// dirUp = false -> wizual zwisa W DÓŁ od stawu (ramiona, nogi, ręce)
    /// </summary>
    Transform Limb(string name, Transform parent, Vector3 jointPos,
                   PrimitiveType shape, float length, float radius,
                   bool dirUp = false, Color? col = null)
    {
        var joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.localPosition = jointPos;
        joint.localRotation = Quaternion.identity;

        float dir = dirUp ? 1f : -1f;

        if (shape == PrimitiveType.Sphere)
        {
            Visual(name + "_Vis", joint,
                   new Vector3(0, dir * radius, 0),
                   Vector3.one * (radius * 2f),
                   PrimitiveType.Sphere, col);
        }
        else
        {
            Visual(name + "_Vis", joint,
                   new Vector3(0, dir * length * 0.5f, 0),
                   new Vector3(radius * 2f, length * 0.5f, radius * 2f),
                   shape, col);
        }

        return joint;
    }

    /// <summary>Tworzy czysto wizualną siatkę (bez collidera) jako dziecko parenta.</summary>
    void Visual(string name, Transform parent, Vector3 localPos, Vector3 scale,
                PrimitiveType shape, Color? col = null)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        var t = go.transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        t.localScale = scale;
        t.localRotation = Quaternion.identity;

        Color c = col ?? bodyColor;
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(sh);
        mat.color = c;
        mat.SetColor("_EmissionColor", c * 0.45f);
        mat.EnableKeyword("_EMISSION");
        go.GetComponent<Renderer>().material = mat;
    }

    // ═══════════════════════════════════════
    //  IDLE
    // ═══════════════════════════════════════
    void Update() { if (state == State.Idle) DoIdle(); }

    void DoIdle()
    {
        idleTimer += Time.deltaTime;
        float s = Mathf.Sin(idleTimer * 1.6f);
        float s2 = -s;

        torso?.SetLocalEuler(s * 1.5f, 0, s * 1f);
        neck?.SetLocalEuler(s * 1f, 0, 0);
        head?.SetLocalEuler(s * 2f, 0, 0);

        shoulderL?.SetLocalEuler(s * 8f, 0, -18f);
        shoulderR?.SetLocalEuler(s2 * 8f, 0, 18f);
        forearmL?.SetLocalEuler(Mathf.Max(0, s * 12f), 0, 0);
        forearmR?.SetLocalEuler(Mathf.Max(0, s2 * 12f), 0, 0);

        thighL?.SetLocalEuler(s * 5f, 0, -2f);
        thighR?.SetLocalEuler(s2 * 5f, 0, 2f);
        shinL?.SetLocalEuler(Mathf.Abs(s) * 4f, 0, 0);
        shinR?.SetLocalEuler(Mathf.Abs(s2) * 4f, 0, 0);
    }

    // ═══════════════════════════════════════
    //  PUBLIC API
    // ═══════════════════════════════════════
    public void PlayHit() { Stop(); activeAnim = StartCoroutine(HitAnim()); }
    public void PlayMiss() { Stop(); activeAnim = StartCoroutine(MissAnim()); }
    public void PlayWin() { Stop(); activeAnim = StartCoroutine(WinAnim()); }
    public void PlayLose() { Stop(); activeAnim = StartCoroutine(LoseAnim()); }
    void Stop() { if (activeAnim != null) StopCoroutine(activeAnim); }

    // ═══════════════════════════════════════
    //  ANIMACJE
    // ═══════════════════════════════════════
    IEnumerator HitAnim()
    {
        state = State.Hit;
        yield return Tween(0.10f, p => {
            shoulderR?.SetLocalEuler(Mathf.Lerp(0, -80f, p), 0, 18f);
            forearmR?.SetLocalEuler(Mathf.Lerp(0, -30f, p), 0, 0);
            torso?.SetLocalEuler(0, Mathf.Lerp(0, facingRight ? -22f : 22f, p), 0);
        });
        yield return Tween(0.18f, p => {
            shoulderR?.SetLocalEuler(Mathf.Lerp(-80f, 0, p), 0, 18f);
            forearmR?.SetLocalEuler(Mathf.Lerp(-30f, 0, p), 0, 0);
            torso?.SetLocalEuler(0, Mathf.Lerp(facingRight ? -22f : 22f, 0, p), 0);
        });
        ResetPose(); state = State.Idle;
    }

    IEnumerator MissAnim()
    {
        state = State.Miss;
        Vector3 bp = hips.localPosition;
        for (int i = 0; i < 8; i++)
        {
            hips.localPosition = bp + new Vector3(Random.Range(-0.07f, 0.07f), 0, 0);
            yield return new WaitForSeconds(0.03f);
        }
        hips.localPosition = bp;

        yield return Tween(0.14f, p => head?.SetLocalEuler(Mathf.Lerp(0, 28f, p), 0, 0));
        yield return new WaitForSeconds(0.10f);
        yield return Tween(0.14f, p => head?.SetLocalEuler(Mathf.Lerp(28f, 0, p), 0, 0));
        ResetPose(); state = State.Idle;
    }

    IEnumerator WinAnim()
    {
        state = State.Win;
        for (int i = 0; i < 3; i++)
        {
            yield return Tween(0.28f, p => {
                float arc = Mathf.Sin(p * Mathf.PI);
                hips.localPosition = hipsBase + Vector3.up * arc * 0.35f;
                shoulderL?.SetLocalEuler(Mathf.Lerp(0, -160f, arc), 0, -22f);
                shoulderR?.SetLocalEuler(Mathf.Lerp(0, -160f, arc), 0, 22f);
                thighL?.SetLocalEuler(Mathf.Lerp(0, -20f, arc), 0, -2f);
                thighR?.SetLocalEuler(Mathf.Lerp(0, -20f, arc), 0, 2f);
                shinL?.SetLocalEuler(Mathf.Lerp(0, 30f, arc), 0, 0);
                shinR?.SetLocalEuler(Mathf.Lerp(0, 30f, arc), 0, 0);
            });
            hips.localPosition = hipsBase;
            yield return new WaitForSeconds(0.05f);
        }
        ResetPose(); state = State.Idle;
    }

    IEnumerator LoseAnim()
    {
        state = State.Lose;
        yield return Tween(0.55f, p => {
            hips.localPosition = Vector3.Lerp(hipsBase, hipsBase - Vector3.up * 0.42f, p);
            thighL?.SetLocalEuler(Mathf.Lerp(0, 82f, p), 0, -2f);
            thighR?.SetLocalEuler(Mathf.Lerp(0, 82f, p), 0, 2f);
            shinL?.SetLocalEuler(Mathf.Lerp(0, -82f, p), 0, 0);
            shinR?.SetLocalEuler(Mathf.Lerp(0, -82f, p), 0, 0);
            torso?.SetLocalEuler(Mathf.Lerp(0, 32f, p), 0, 0);
            head?.SetLocalEuler(Mathf.Lerp(0, -20f, p), 0, 0);
            shoulderL?.SetLocalEuler(Mathf.Lerp(0, 42f, p), 0, -14f);
            shoulderR?.SetLocalEuler(Mathf.Lerp(0, 42f, p), 0, 14f);
        });

        yield return new WaitForSeconds(1.8f);

        Vector3 kp = hips.localPosition;
        yield return Tween(0.35f, p => {
            hips.localPosition = Vector3.Lerp(kp, hipsBase, p);
            thighL?.SetLocalEuler(Mathf.Lerp(82f, 0, p), 0, -2f);
            thighR?.SetLocalEuler(Mathf.Lerp(82f, 0, p), 0, 2f);
            shinL?.SetLocalEuler(Mathf.Lerp(-82f, 0, p), 0, 0);
            shinR?.SetLocalEuler(Mathf.Lerp(-82f, 0, p), 0, 0);
            torso?.SetLocalEuler(Mathf.Lerp(32f, 0, p), 0, 0);
            head?.SetLocalEuler(Mathf.Lerp(-20f, 0, p), 0, 0);
            shoulderL?.SetLocalEuler(Mathf.Lerp(42f, 0, p), 0, -14f);
            shoulderR?.SetLocalEuler(Mathf.Lerp(42f, 0, p), 0, 14f);
        });

        hips.localPosition = hipsBase;
        ResetPose(); state = State.Idle;
    }

    // ═══════════════════════════════════════
    //  HELPERS
    // ═══════════════════════════════════════
    IEnumerator Tween(float dur, System.Action<float> apply)
    {
        float t = 0f;
        while (t < dur) { t += Time.deltaTime; apply(Mathf.Clamp01(t / dur)); yield return null; }
        apply(1f);
    }

    void ResetPose()
    {
        hips.localPosition = hipsBase;
        torso?.SetLocalEuler(0, 0, 0); neck?.SetLocalEuler(0, 0, 0);
        head?.SetLocalEuler(0, 0, 0);
        shoulderL?.SetLocalEuler(0, 0, 0); forearmL?.SetLocalEuler(0, 0, 0);
        shoulderR?.SetLocalEuler(0, 0, 0); forearmR?.SetLocalEuler(0, 0, 0);
        thighL?.SetLocalEuler(0, 0, 0); shinL?.SetLocalEuler(0, 0, 0);
        thighR?.SetLocalEuler(0, 0, 0); shinR?.SetLocalEuler(0, 0, 0);
    }
}

// Extension żeby skrócić kod animacji
static class TransformExt
{
    public static void SetLocalEuler(this Transform t, float x, float y, float z)
    {
        if (t != null) t.localRotation = Quaternion.Euler(x, y, z);
    }
}