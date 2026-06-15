using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.Rendering;

public class NeonThrustSceneBuilder : EditorWindow
{
    [MenuItem("Tools/Neon Thrust/Build Scene")]
    public static void BuildScene()
    {
        if (!EditorUtility.DisplayDialog("Neon Thrust v5", "Zbudować scenę?", "Tak", "Anuluj"))
            return;

        var old = GameObject.Find("=== NEON THRUST ===");
        if (old != null) DestroyImmediate(old);

        GameObject root = new GameObject("=== NEON THRUST ===");

        SetupCamera();
        SetupLighting(root);
        BuildBackground(root);
        var (p1C, p2C) = BuildCharacters(root);
        var (p1L, p2L) = BuildLanes(root);
        BeatClock clock = BuildBeatClock(root);
        GameObject canvasGO = BuildUI(root);
        BuildGameManager(root, p1L, p2L, p1C, p2C, clock, canvasGO);

        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("Gotowe!", "▶ Play\n\nP1: A S W D\nP2: ← ↓ ↑ →", "OK");
    }

    static Shader Sh()
    {
        var s = Shader.Find("Universal Render Pipeline/Lit");
        return s != null ? s : Shader.Find("Standard");
    }

    static Material Mat(Color col, float em = 0f)
    {
        var m = new Material(Sh()) { color = col };
        if (em > 0f) { m.SetColor("_EmissionColor", col * em); m.EnableKeyword("_EMISSION"); }
        return m;
    }

    static void Paint(GameObject g, Color col, float em = 0f)
    {
        var r = g.GetComponent<Renderer>();
        if (r) r.sharedMaterial = Mat(col, em);
    }

    static void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        cam.transform.position = new Vector3(0, 0.5f, -12f);
        cam.transform.rotation = Quaternion.Euler(3f, 0, 0);
        cam.fieldOfView = 70f;
        cam.backgroundColor = new Color(0.03f, 0.03f, 0.09f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 50f;
    }

    static void SetupLighting(GameObject root)
    {
        var dir = Object.FindFirstObjectByType<Light>();
        if (dir && dir.type == LightType.Directional)
        { dir.color = new Color(0.1f, 0.1f, 0.25f); dir.intensity = 0.2f; }

        PL(root, "PL_Pink", new Vector3(-4.5f, 3f, -1f), new Color(0.96f, 0.44f, 0.71f), 8f, 12f);
        PL(root, "PL_Cyan", new Vector3(4.5f, 3f, -1f), new Color(0.22f, 0.74f, 0.98f), 8f, 12f);
        PL(root, "PL_Purple", new Vector3(0f, 4f, -2f), new Color(0.55f, 0.15f, 1f), 5f, 9f);
        PL(root, "PL_St_L", new Vector3(-8f, 4f, 2f), new Color(1f, 0.85f, 0.4f), 3f, 7f);
        PL(root, "PL_St_R", new Vector3(8f, 4f, 2f), new Color(1f, 0.85f, 0.4f), 3f, 7f);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.04f, 0.04f, 0.12f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.07f);
        RenderSettings.fogStartDistance = 15f;
        RenderSettings.fogEndDistance = 35f;
    }

    static void PL(GameObject root, string n, Vector3 p, Color c, float i, float r)
    {
        var go = new GameObject(n);
        go.transform.SetParent(root.transform);
        go.transform.position = p;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = i; l.range = r;
    }

    static void BuildBackground(GameObject root)
    {
        var bg = new GameObject("BG");
        bg.transform.SetParent(root.transform);

        var floor = Cube(bg, "Floor", new Vector3(0, -2.3f, 4f), new Vector3(30f, 0.05f, 12f),
            new Color(0.11f, 0.11f, 0.17f));

        Cube(bg, "Divider", new Vector3(0, 0, 0.2f), new Vector3(0.04f, 11f, 0.04f),
            new Color(0.55f, 0.15f, 1f), 3f);

        float[,] bld = {
            {-11f,8f,3.5f,1f,10f}, {-7.5f,6f,2.8f,1f,9f}, {-4.5f,5f,2.5f,0.9f,7f},
            { 4.5f,5f,2.5f,0.9f,7f},{ 7.5f,7f,2.8f,1f,9f},{11f,9f,3.5f,1f,10f},
            {-9f,5f,2.5f,0.9f,13f},{-5.5f,4f,2f,0.9f,12f},
            { 5.5f,4f,2f,0.9f,13f},{ 9f,4.5f,2.5f,0.9f,12f}
        };
        for (int i = 0; i < bld.GetLength(0); i++)
        {
            float x = bld[i, 0], h = bld[i, 1], w = bld[i, 2], d = bld[i, 3], z = bld[i, 4];
            var b = Cube(bg, "Bld" + i, new Vector3(x, h / 2f - 2.3f, z), new Vector3(w, h, d),
                new Color(0.09f, 0.11f, 0.17f));
            AddWindows(b, w, h, d);
        }
    }

    static void AddWindows(GameObject bld, float w, float h, float d)
    {
        int rows = Mathf.Max(2, (int)(h / 0.9f)), cols = Mathf.Max(1, (int)(w / 0.9f));
        Color wc = Random.value > 0.5f ? new Color(0.3f, 0.55f, 1f) : new Color(1f, 0.9f, 0.45f);
        for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++)
            {
                if (Random.value < 0.35f) continue;
                float wx = Mathf.Lerp(-w * 0.35f, w * 0.35f, cols > 1 ? (float)c / (cols - 1) : 0.5f);
                float wy = Mathf.Lerp(-h * 0.38f, h * 0.38f, rows > 1 ? (float)r / (rows - 1) : 0.5f);
                var win = Cube(bld, "W", new Vector3(wx, wy, -d * 0.55f),
                    new Vector3(0.18f / w, 0.14f / h, 0.05f), wc * Random.Range(0.6f, 1f), 1.3f);
            }
    }

    static (CharacterAnimator p1, CharacterAnimator p2) BuildCharacters(GameObject root)
    {
        var p1go = new GameObject("Char_P1");
        p1go.transform.SetParent(root.transform);
        p1go.transform.position = new Vector3(-2.5f, -1.3f, 0f);
        var p1 = p1go.AddComponent<CharacterAnimator>();
        p1.bodyColor = new Color(0.96f, 0.44f, 0.71f);
        p1.facingRight = true;

        var p2go = new GameObject("Char_P2");
        p2go.transform.SetParent(root.transform);
        p2go.transform.position = new Vector3(2.5f, -1.3f, 0f);
        var p2 = p2go.AddComponent<CharacterAnimator>();
        p2.bodyColor = new Color(0.22f, 0.74f, 0.98f);
        p2.facingRight = false;

        return (p1, p2);
    }

    const float LANE_W = 0.70f;
    const float LANE_GAP = 0.06f;
    const float P1_START = -5.475f;
    const float P2_START = 3.825f;

    static (RhythmLane[] p1, RhythmLane[] p2) BuildLanes(GameObject root)
    {
        var lr = new GameObject("Lanes");
        lr.transform.SetParent(root.transform);

        var dirs = new RhythmLane.ArrowDirection[]
        {
            RhythmLane.ArrowDirection.Left,
            RhythmLane.ArrowDirection.Down,
            RhythmLane.ArrowDirection.Up,
            RhythmLane.ArrowDirection.Right
        };
        KeyCode[] p1Keys = { KeyCode.A, KeyCode.S, KeyCode.W, KeyCode.D };
        KeyCode[] p2Keys = { KeyCode.LeftArrow, KeyCode.DownArrow, KeyCode.UpArrow, KeyCode.RightArrow };

        RhythmLane[] p1L = new RhythmLane[4];
        RhythmLane[] p2L = new RhythmLane[4];

        for (int i = 0; i < 4; i++)
        {
            float p1X = P1_START + i * (LANE_W + LANE_GAP) + LANE_W * 0.5f;
            float p2X = P2_START + i * (LANE_W + LANE_GAP) + LANE_W * 0.5f;

            p1L[i] = MakeLane(lr, "P1_" + i, 1, p1X, dirs[i], p1Keys[i]);
            p2L[i] = MakeLane(lr, "P2_" + i, 2, p2X, dirs[i], p2Keys[i]);
        }

        return (p1L, p2L);
    }

    static RhythmLane MakeLane(GameObject parent, string name, int player,
        float x, RhythmLane.ArrowDirection dir, KeyCode key)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform);
        go.transform.position = new Vector3(x, 0, 0);

        var lane = go.AddComponent<RhythmLane>();
        lane.playerIndex = player;
        lane.direction = dir;
        lane.key = key;
        lane.laneWidth = LANE_W;
        lane.spawnY = 7.5f;
        lane.hitY = -2.0f;
        lane.noteSpeed = 5.2f;
        lane.hitWindow = 0.21f;
        lane.spawnEveryBeats = 2;
        lane.spawnChance = 0.65f;

        Color col = player == 1
            ? new Color(0.96f, 0.44f, 0.71f, 0.45f)
            : new Color(0.22f, 0.74f, 0.98f, 0.45f);

        var hz = Cube(go, "HitZone",
            new Vector3(0, -2.0f, 0),
            new Vector3(LANE_W * 0.92f, LANE_W * 0.92f, 0.08f), col, 0.6f);
        lane.hitZoneMarker = hz.transform;

        Cube(go, "Guide",
            new Vector3(0, 2.5f, 0.06f),
            new Vector3(0.025f, 10f, 0.025f), col, 0.4f);

        lane.hitParticles = MakePS(go.transform, player, true);
        lane.missParticles = MakePS(go.transform, player, false);

        return lane;
    }

    static ParticleSystem MakePS(Transform parent, int player, bool hit)
    {
        var go = new GameObject(hit ? "HitFX" : "MissFX");
        go.transform.SetParent(parent);
        go.transform.localPosition = new Vector3(0, -2.0f, -0.2f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false; main.loop = false;
        main.startLifetime = hit ? 0.5f : 0.3f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
        main.maxParticles = hit ? 18 : 10;
        main.startColor = hit
            ? (player == 1 ? new Color(1f, 0.7f, 0.9f) : new Color(0.5f, 0.9f, 1f))
            : new Color(1f, 0.25f, 0.25f);
        var em = ps.emission;
        em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(hit ? 16 : 8)) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 0.12f;
        return ps;
    }

    static BeatClock BuildBeatClock(GameObject root)
    {
        var go = new GameObject("BeatClock");
        go.transform.SetParent(root.transform);
        var bc = go.AddComponent<BeatClock>();
        bc.bpm = 128;
        return bc;
    }

    static GameObject BuildUI(GameObject root)
    {
        var cgo = new GameObject("Canvas");
        cgo.transform.SetParent(root.transform);
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var sc = cgo.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);

        cgo.AddComponent<GraphicRaycaster>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Txt(cgo, "RoundLabel", "RUNDA 1", new Vector2(0, -40), 32, TextAnchor.UpperCenter, Color.white, font);

        Image[] dots = new Image[7];

        for (int i = 0; i <= 6; i++)
        {
            float x = Mathf.Lerp(-180f, 180f, (float)i / 6f);

            GameObject dotGO = Img(cgo, $"Dot_{i}", new Vector2(x, 450), new Vector2(22, 22), Color.gray);
            dots[i] = dotGO.GetComponent<Image>();  // ✅ pobieramy Image z GameObject
        }

        Txt(cgo, "MessageLabel", "", new Vector2(0, -110), 48, TextAnchor.UpperCenter, Color.white, font);

        Txt(cgo, "P1AccLabel", "0 (0%)", new Vector2(-750, -60), 22, TextAnchor.UpperLeft, new Color(0.96f, 0.44f, 0.71f), font);
        Txt(cgo, "P2AccLabel", "0 (0%)", new Vector2(750, -60), 22, TextAnchor.UpperRight, new Color(0.22f, 0.74f, 0.98f), font);

        // ✅ TŁO PASKA
        GameObject barBg = Img(cgo, "AccBarBG",
            new Vector2(0, -145),
            new Vector2(500, 14),
            new Color(0.07f, 0.07f, 0.16f));

        // RÓŻOWA CZĘŚĆ (lewa)
        GameObject pinkPart = Img(barBg, "PinkPart",
            Vector2.zero,
            Vector2.zero,
            new Color(0.96f, 0.44f, 0.71f));

        RectTransform pinkRT = pinkPart.GetComponent<RectTransform>();
        pinkRT.anchorMin = new Vector2(0f, 0f);
        pinkRT.anchorMax = new Vector2(0.5f, 1f);
        pinkRT.offsetMin = Vector2.zero;
        pinkRT.offsetMax = Vector2.zero;

        // NIEBIESKA CZĘŚĆ (prawa)
        GameObject bluePart = Img(barBg, "BluePart",
            Vector2.zero,
            Vector2.zero,
            new Color(0.22f, 0.74f, 0.98f));

        RectTransform blueRT = bluePart.GetComponent<RectTransform>();
        blueRT.anchorMin = new Vector2(0.5f, 0f);
        blueRT.anchorMax = new Vector2(1f, 1f);
        blueRT.offsetMin = Vector2.zero;
        blueRT.offsetMax = Vector2.zero;

        // ✅ MARKER
        GameObject markerGO = Img(barBg, "BarMarker",
     Vector2.zero,
     new Vector2(8, 22),
     Color.white);

        RectTransform markerRT = markerGO.GetComponent<RectTransform>();
        markerRT.anchorMin = new Vector2(0.5f, 0.5f);
        markerRT.anchorMax = new Vector2(0.5f, 0.5f);
        markerRT.pivot = new Vector2(0.5f, 0.5f);
        markerRT.anchoredPosition = Vector2.zero;

        markerGO.transform.SetAsLastSibling();

        var rop = Img(cgo, "RoundOverPanel", Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.85f));
        rop.GetComponent<RectTransform>().anchorMin = rop.GetComponent<RectTransform>().anchorMax = Vector2.one;
        rop.GetComponent<RectTransform>().offsetMin = rop.GetComponent<RectTransform>().offsetMax = Vector2.zero;
        rop.SetActive(false);

        Txt(rop, "RoundOverText", "WYGRYWA!", new Vector2(0, 60), 36, TextAnchor.MiddleCenter, Color.white, font);
        Txt(rop, "RoundOverSub", "", new Vector2(0, 10), 18, TextAnchor.MiddleCenter, new Color(0.7f, 0.7f, 0.7f), font);
        Txt(rop, "CountdownNextRound", "", new Vector2(0, -40), 20, TextAnchor.MiddleCenter, Color.white, font);

        // Zapisz referencje do późniejszego podpięcia
        var gm = root.transform.Find("GameManager")?.GetComponent<NeonGameManager>();
        if (gm != null) gm.ropeDots = dots;

        return cgo;
    }

    static void BuildGameManager(GameObject root,
    RhythmLane[] p1L, RhythmLane[] p2L,
    CharacterAnimator p1C, CharacterAnimator p2C,

    BeatClock clock, GameObject canvasGO)

    {
        var go = new GameObject("GameManager");
        go.transform.SetParent(root.transform);
        var gm = go.AddComponent<NeonGameManager>();

        gm.p1Lanes = p1L;
        gm.p2Lanes = p2L;
        gm.p1Character = p1C;
        gm.p2Character = p2C;

        Transform ct = canvasGO.transform;

        gm.roundLabel = ct.Find("RoundLabel")?.GetComponent<Text>();
        gm.messageLabel = ct.Find("MessageLabel")?.GetComponent<Text>();
        gm.p1AccLabel = ct.Find("P1AccLabel")?.GetComponent<Text>();
        gm.p2AccLabel = ct.Find("P2AccLabel")?.GetComponent<Text>();
        gm.barMarker = ct.Find("AccBarBG/BarMarker")?.GetComponent<RectTransform>();
        gm.pinkPart = ct.Find("AccBarBG/PinkPart")?.GetComponent<RectTransform>();
        gm.bluePart = ct.Find("AccBarBG/BluePart")?.GetComponent<RectTransform>();

        // Automatycznie zbierz wszystkie kółka
        gm.ropeDots = new Image[7];
        for (int i = 0; i <= 6; i++)
            gm.ropeDots[i] = ct.Find($"Dot_{i}")?.GetComponent<Image>();

        gm.roundOverPanel = ct.Find("RoundOverPanel")?.gameObject;
        gm.roundOverText = ct.Find("RoundOverPanel/RoundOverText")?.GetComponent<Text>();
        gm.roundOverSub = ct.Find("RoundOverPanel/RoundOverSub")?.GetComponent<Text>();
        gm.countdownNextRound = ct.Find("RoundOverPanel/CountdownNextRound")?.GetComponent<Text>();
    }

    static GameObject Cube(GameObject parent, string name, Vector3 pos, Vector3 scale, Color col, float em = 0f)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent.transform);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        DestroyImmediate(g.GetComponent<Collider>());
        Paint(g, col, em);
        return g;
    }

    static Text Txt(GameObject parent, string name, string text, Vector2 apos,
        int size, TextAnchor anchor, Color col, Font font)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = apos;
        rt.sizeDelta = new Vector2(700, 80);
        var t = go.AddComponent<Text>();
        t.text = text; t.fontSize = size; t.alignment = anchor;
        t.color = col; t.font = font;
        return t;
    }

    static GameObject Img(GameObject parent, string name, Vector2 apos, Vector2 size, Color col)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = apos;
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        img.color = col;

        return go;   // ✅ zwracamy GameObject
    }
}