using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class NeonGameManager : MonoBehaviour
{
    public static NeonGameManager Instance;

    [Header("Ustawienia")]
    public float roundDuration = 20f;
    public float countdownDuration = 3f;
    public float roundOverShowTime = 3f;
    public float barSmoothSpeed = 10f;

    [Header("Przeciąganie liny (0–6)")]
    public int minRope = 0;
    public int maxRope = 6;
    public int startRope = 3;

    int ropePosition;
    private float currentMarkerX;

    [Header("Referencje")]
    public RhythmLane[] p1Lanes;
    public RhythmLane[] p2Lanes;
    public CharacterAnimator p1Character;
    public CharacterAnimator p2Character;

    [Header("UI")]
    public Text roundLabel;
    public Text messageLabel;
    public Text p1AccLabel;
    public Text p2AccLabel;
    public RectTransform barMarker;
    public Image[] ropeDots;

    public GameObject roundOverPanel;
    public Text roundOverText;
    public Text roundOverSub;
    public Text countdownNextRound;
    public RectTransform pinkPart;
    public RectTransform bluePart;

    [HideInInspector] public int currentRound = 1;
    [HideInInspector] public bool roundActive = false;

    int p1Hits, p1Total, p2Hits, p2Total;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        ropePosition = startRope;
        UpdateDots();
        UpdateRoundUI();
        StartCoroutine(RoundRoutine());
    }

    void Update()
    {
        if (pinkPart == null || bluePart == null) return;

        int diff = p1Hits - p2Hits;

        float maxSwing = 5f; // ile punktów = pełne przesunięcie
        float t = Mathf.Clamp(diff / maxSwing, -1f, 1f);

        // środek to 0.5
        float pinkRatio = 0.5f + (t * 0.5f);

        pinkRatio = Mathf.Clamp01(pinkRatio);

        pinkPart.anchorMax = new Vector2(pinkRatio, 1f);
        bluePart.anchorMin = new Vector2(pinkRatio, 0f);

        // Marker zawsze na granicy
        if (barMarker != null)
            barMarker.anchorMin = barMarker.anchorMax = new Vector2(pinkRatio, 0.5f);
    }

    IEnumerator RoundRoutine()
    {
        while (true)
        {
            yield return StartCoroutine(PlayRound());
            yield return StartCoroutine(ShowRoundResult());
        }
    }

    IEnumerator PlayRound()
    {
        roundOverPanel?.SetActive(false);

        p1Hits = p1Total = p2Hits = p2Total = 0;
        UpdateRoundUI();
        SetAllLanesActive(false);

        for (int i = (int)countdownDuration; i > 0; i--)
        {
            ShowMsg(i.ToString());
            yield return new WaitForSeconds(1f);
        }

        ShowMsg("FIGHT!");
        yield return new WaitForSeconds(0.4f);
        ShowMsg("");

        SetAllLanesActive(true);
        roundActive = true;
        BeatClock.Instance?.StartClock();

        float elapsed = 0f;
        while (elapsed < roundDuration)
        {
            elapsed += Time.deltaTime;
            float remaining = roundDuration - elapsed;
            if (remaining <= 5f)
                ShowMsg(Mathf.CeilToInt(remaining).ToString());

            yield return null;
        }

        roundActive = false;
        SetAllLanesActive(false);
        BeatClock.Instance?.StopClock();
        ShowMsg("");
    }

    IEnumerator ShowRoundResult()
    {
        float p1Acc = p1Total > 0 ? (float)p1Hits / p1Total : 0f;
        float p2Acc = p2Total > 0 ? (float)p2Hits / p2Total : 0f;

        string winner = "REMIS";

        if (p1Hits > p2Hits)
            winner = "P1";
        else if (p2Hits > p1Hits)
            winner = "P2";
        else
        {
            if (p1Acc > p2Acc) winner = "P1";
            else if (p2Acc > p1Acc) winner = "P2";
        }

        if (winner == "P1")
        {
            ropePosition++;
            p1Character?.PlayWin();
            p2Character?.PlayLose();
        }
        else if (winner == "P2")
        {
            ropePosition--;
            p2Character?.PlayWin();
            p1Character?.PlayLose();
        }

        ropePosition = Mathf.Clamp(ropePosition, minRope, maxRope);
        UpdateDots();

        bool matchOver = ropePosition <= minRope || ropePosition >= maxRope;

        string titleText = matchOver
            ? (ropePosition >= maxRope ? "GRACZ 1 WYGRYWA MECZ!" : "GRACZ 2 WYGRYWA MECZ!")
            : winner == "REMIS" ? "REMIS!"
            : $"GRACZ {(winner == "P1" ? "1" : "2")} WYGRYWA RUNDĘ!";

        roundOverPanel?.SetActive(true);
        if (roundOverText) roundOverText.text = titleText;
        if (roundOverSub) roundOverSub.text = $"P1: {p1Hits}/{p1Total}  |  P2: {p2Hits}/{p2Total}";

        for (int i = (int)roundOverShowTime; i > 0; i--)
        {
            if (countdownNextRound)
                countdownNextRound.text = matchOver ? $"Nowy mecz za {i}..." : $"Następna runda za {i}...";
            yield return new WaitForSeconds(1f);
        }

        roundOverPanel?.SetActive(false);

        if (matchOver)
        {
            ropePosition = startRope;
            currentRound = 1;
            UpdateDots();
        }
        else currentRound++;

        UpdateRoundUI();
    }

    public void RegisterHit(int player)
    {
        if (!roundActive) return;
        if (player == 1) { p1Hits++; p1Total++; }
        else { p2Hits++; p2Total++; }
    }

    public void RegisterMiss(int player)
    {
        if (!roundActive) return;
        if (player == 1) p1Total++;
        else p2Total++;
    }

    void UpdateDots()
    {
        if (ropeDots == null || ropeDots.Length < 7) return;

        Color p1Col = new Color(0.96f, 0.44f, 0.71f);  // różowy
        Color p2Col = new Color(0.22f, 0.74f, 0.98f);  // niebieski
        Color neutral = new Color(0.8f, 0.8f, 0.8f);   // środek

        for (int i = 0; i <= 6; i++)
        {
            if (i < ropePosition)
            {
                ropeDots[i].color = p1Col;
            }
            else if (i > ropePosition)
            {
                ropeDots[i].color = p2Col;
            }
            else
            {
                ropeDots[i].color = neutral;
            }
        }
    }

    void UpdateRoundUI()
    {
        if (roundLabel) roundLabel.text = $"RUNDA {currentRound}";

        float p1Pct = p1Total > 0 ? (float)p1Hits / p1Total * 100f : 0f;
        float p2Pct = p2Total > 0 ? (float)p2Hits / p2Total * 100f : 0f;

        if (p1AccLabel) p1AccLabel.text = $"{p1Hits} ({Mathf.RoundToInt(p1Pct)}%)";
        if (p2AccLabel) p2AccLabel.text = $"{p2Hits} ({Mathf.RoundToInt(p2Pct)}%)";
    }

    void SetAllLanesActive(bool v)
    {
        foreach (var l in p1Lanes) l?.SetActive(v);
        foreach (var l in p2Lanes) l?.SetActive(v);
    }

    void ShowMsg(string msg)
    {
        if (messageLabel) messageLabel.text = msg;
    }
}