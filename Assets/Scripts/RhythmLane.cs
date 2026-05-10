using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class RhythmLane : MonoBehaviour
{
    [Header("Konfiguracja")]
    public int playerIndex = 1;
    public ArrowDirection direction;
    public KeyCode key;

    [Header("Geometria pasa")]
    public float laneWidth = 0.7f;
    public float spawnY = 7f;
    public float hitY = -2.0f;
    public float noteSpeed = 5f;

    [Header("Rytm")]
    public int spawnEveryBeats = 2;
    [Range(0f, 1f)]
    public float spawnChance = 0.65f;

    [Header("Trafienie")]
    public float hitWindow = 0.22f;

    [Header("Referencje")]
    public Transform hitZoneMarker;
    public ParticleSystem hitParticles;
    public ParticleSystem missParticles;

    public enum ArrowDirection { Left, Down, Up, Right }

    bool laneActive = false;
    List<ArrowNote> activeNotes = new List<ArrowNote>();
    AudioSource audioSrc;
    CharacterAnimator character;
    int beatCounter = 0;

    static readonly Color P1Col = new Color(0.96f, 0.44f, 0.71f);
    static readonly Color P2Col = new Color(0.22f, 0.74f, 0.98f);

    AudioClip sfxHit, sfxMiss;

    void Awake()
    {
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.spatialBlend = 0f;
        sfxHit  = MakeTone(880f, 0.07f, true);
        sfxMiss = MakeTone(180f, 0.10f, false);
    }

    void Start()
    {
        character = playerIndex == 1
            ? NeonGameManager.Instance?.p1Character
            : NeonGameManager.Instance?.p2Character;
    }

    void Update()
    {
        if (!laneActive) return;
        if (Input.GetKeyDown(key)) TryHit();

        for (int i = activeNotes.Count - 1; i >= 0; i--)
        {
            var n = activeNotes[i];
            if (n == null) { activeNotes.RemoveAt(i); continue; }
            if (!n.WasHit && n.transform.position.y < hitY - 1.0f)
            {
                DoMiss(n);
                activeNotes.RemoveAt(i);
                Destroy(n.gameObject);
            }
        }
    }

    void TryHit()
    {
        ArrowNote best = null;
        float bestDist = float.MaxValue;
        foreach (var n in activeNotes)
        {
            if (n == null || n.WasHit) continue;
            float dist = Mathf.Abs(n.transform.position.y - hitY);
            if ((dist / noteSpeed) <= hitWindow && dist < bestDist)
            { bestDist = dist; best = n; }
        }

        if (best != null)
        {
            best.WasHit = true;
            activeNotes.Remove(best);
            DoHit(best);
            Destroy(best.gameObject, 0.04f);
        }
        else FlashZone(false);
    }

    void DoHit(ArrowNote n)
    {
        NeonGameManager.Instance?.RegisterHit(playerIndex);
        hitParticles?.Play();
        audioSrc.PlayOneShot(sfxHit, 0.85f);
        FlashZone(true);
        character?.PlayHit();
    }

    void DoMiss(ArrowNote n)
    {
        NeonGameManager.Instance?.RegisterMiss(playerIndex);
        missParticles?.Play();
        audioSrc.PlayOneShot(sfxMiss, 0.4f);
        FlashZone(false);
        character?.PlayMiss();
    }

    void FlashZone(bool hit)
    {
        if (hitZoneMarker == null) return;
        StopCoroutine("FlashCo");
        StartCoroutine(FlashCo(hit));
    }

    IEnumerator FlashCo(bool hit)
    {
        var rend = hitZoneMarker.GetComponent<Renderer>();
        if (rend == null) yield break;
        Color orig = rend.material.color;
        rend.material.color = hit ? new Color(1f, 0.95f, 0.15f) : new Color(1f, 0.15f, 0.15f);
        yield return new WaitForSeconds(0.12f);
        rend.material.color = orig;
    }

    // ── Aktywacja ─────────────────────────────────

    public void SetActive(bool active)
    {
        laneActive = active;
        if (!active)
        {
            if (BeatClock.Instance != null) BeatClock.Instance.OnBeat -= OnBeat;
            foreach (var n in activeNotes) if (n != null) Destroy(n.gameObject);
            activeNotes.Clear();
        }
        else
        {
            beatCounter = Random.Range(0, spawnEveryBeats);
            if (BeatClock.Instance != null) BeatClock.Instance.OnBeat += OnBeat;
        }
    }

    void OnBeat(int idx)
    {
        if (!laneActive) return;
        beatCounter++;
        if (beatCounter < spawnEveryBeats) return;
        beatCounter = 0;
        if (Random.value <= spawnChance) SpawnNote();
    }

    // ── Tworzenie nuty ────────────────────────────

    void SpawnNote()
    {
        GameObject obj = BuildNote();
        obj.transform.position = new Vector3(transform.position.x, spawnY, transform.position.z - 0.1f);
        ArrowNote note = obj.AddComponent<ArrowNote>();
        note.speed = noteSpeed;
        activeNotes.Add(note);
    }

    /// <summary>
    /// Strzałka zbudowana z płaskich kostek ułożonych jak ikona 2D:
    /// - Korpus: pionowy prostokąt (trzon strzałki)
    /// - Grot: dwa ukośne paski (V-shape) na czubku
    /// Cały obiekt NIE jest obracany - zamiast tego układamy paski inaczej dla każdego kierunku.
    /// Dzięki temu nuta zawsze zajmuje dokładnie szerokość pasa i nie wychodzi poza kolumnę.
    /// </summary>
    GameObject BuildNote()
    {
        Color col = playerIndex == 1 ? P1Col : P2Col;
        float w = laneWidth * 0.72f;   // całkowita szerokość nuty = 72% szerokości pasa
        float thick = w * 0.28f;       // grubość kresek
        float depth = 0.12f;           // głębokość (Z)

        GameObject root = new GameObject("Note_" + direction);

        switch (direction)
        {
            case ArrowDirection.Up:
                // Trzon: pionowy pasek na środku
                Bar(root, col, new Vector3(0, -w*0.15f, 0), new Vector3(thick, w*0.6f, depth));
                // Grot góra: dwa ukośne paski tworzące ^
                Bar(root, col, new Vector3(-w*0.22f,  w*0.28f, 0), new Vector3(thick, w*0.45f, depth), -35f);
                Bar(root, col, new Vector3( w*0.22f,  w*0.28f, 0), new Vector3(thick, w*0.45f, depth),  35f);
                break;

            case ArrowDirection.Down:
                // Trzon
                Bar(root, col, new Vector3(0,  w*0.15f, 0), new Vector3(thick, w*0.6f, depth));
                // Grot dół: dwa ukośne paski tworzące V
                Bar(root, col, new Vector3(-w*0.22f, -w*0.28f, 0), new Vector3(thick, w*0.45f, depth),  35f);
                Bar(root, col, new Vector3( w*0.22f, -w*0.28f, 0), new Vector3(thick, w*0.45f, depth), -35f);
                break;

            case ArrowDirection.Left:
                // Trzon: poziomy pasek
                Bar(root, col, new Vector3( w*0.15f, 0, 0), new Vector3(w*0.6f, thick, depth));
                // Grot lewo: < shape
                Bar(root, col, new Vector3(-w*0.28f, -w*0.22f, 0), new Vector3(w*0.45f, thick, depth), -35f);
                Bar(root, col, new Vector3(-w*0.28f,  w*0.22f, 0), new Vector3(w*0.45f, thick, depth),  35f);
                break;

            case ArrowDirection.Right:
                // Trzon: poziomy pasek
                Bar(root, col, new Vector3(-w*0.15f, 0, 0), new Vector3(w*0.6f, thick, depth));
                // Grot prawo: > shape
                Bar(root, col, new Vector3( w*0.28f, -w*0.22f, 0), new Vector3(w*0.45f, thick, depth),  35f);
                Bar(root, col, new Vector3( w*0.28f,  w*0.22f, 0), new Vector3(w*0.45f, thick, depth), -35f);
                break;
        }

        return root;
    }

    // Tworzy jeden pasek (Cube) z opcjonalnym obrotem Z
    void Bar(GameObject parent, Color col, Vector3 lpos, Vector3 lscale, float rotZ = 0f)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent.transform);
        g.transform.localPosition = lpos;
        g.transform.localScale = lscale;
        if (rotZ != 0f) g.transform.localRotation = Quaternion.Euler(0, 0, rotZ);

        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(sh);
        mat.color = col;
        mat.SetColor("_EmissionColor", col * 2f);
        mat.EnableKeyword("_EMISSION");
        g.GetComponent<Renderer>().material = mat;
    }

    AudioClip MakeTone(float freq, float dur, bool bright)
    {
        int sr = 44100, n = (int)(sr * dur);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float env = Mathf.Pow(1f - t / dur, 2f);
            float w = Mathf.Sin(2f * Mathf.PI * freq * t);
            if (bright) w += 0.2f * Mathf.Sin(4f * Mathf.PI * freq * t);
            d[i] = w * env * 0.55f;
        }
        var c = AudioClip.Create(bright ? "Hit" : "Miss", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }
}
