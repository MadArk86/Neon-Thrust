using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Główny manager gry Neon Thrust.
/// Zarządza rundami, arenami, życiami i wynikami.
/// Umieść na pustym GameObject "GameManager".
/// </summary>
public class NeonGameManager : MonoBehaviour
{
    public static NeonGameManager Instance;

    [Header("Ustawienia gry")]
    public int maxLives = 3;
    public int maxArenas = 5;
    public float roundDuration = 20f;       // sekund na rundę
    public float countdownDuration = 3f;

    [Header("Referencje")]
    public RhythmLane[] p1Lanes;            // 4 pasy gracza 1
    public RhythmLane[] p2Lanes;            // 4 pasy gracza 2
    public CharacterAnimator p1Character;
    public CharacterAnimator p2Character;

    [Header("UI")]
    public Text roundLabel;
    public Text arenaLabel;
    public Text messageLabel;
    public Text p1AccLabel;
    public Text p2AccLabel;
    public Image p1AccBar;
    public Image p2AccBar;
    public GameObject[] p1LifeIcons;
    public GameObject[] p2LifeIcons;
    public GameObject roundOverPanel;
    public Text roundOverText;
    public Text roundOverSub;

    // Stan gry
    [HideInInspector] public int p1Lives;
    [HideInInspector] public int p2Lives;
    [HideInInspector] public int currentArena = 1;
    [HideInInspector] public int currentRound = 1;
    [HideInInspector] public bool roundActive = false;

    int p1Hits, p1Total, p2Hits, p2Total;

    void Awake() => Instance = this;

    void Start()
    {
        p1Lives = maxLives;
        p2Lives = maxLives;
        RefreshLifeIcons();
        StartCoroutine(StartRound());
    }

    // ──────────────────────────────────────
    // RUNDA
    // ──────────────────────────────────────

    public IEnumerator StartRound()
    {
        roundOverPanel?.SetActive(false);
        p1Hits = p1Total = p2Hits = p2Total = 0;

        UpdateRoundUI();
        SetAllLanesActive(false);

        // Odliczanie
        for (int i = (int)countdownDuration; i > 0; i--)
        {
            ShowMessage(i.ToString());
            yield return new WaitForSeconds(1f);
        }
        ShowMessage("FIGHT!");
        yield return new WaitForSeconds(0.5f);
        ShowMessage("");

        SetAllLanesActive(true);
        roundActive = true;

        // Start metronomu (synchronizuje nuty z beatem)
        BeatClock.Instance?.StartClock();

        // Timer rundy
        float elapsed = 0f;
        while (elapsed < roundDuration)
        {
            elapsed += Time.deltaTime;
            UpdateAccBars();
            yield return null;
        }

        EndRound();
    }

    void EndRound()
    {
        roundActive = false;
        SetAllLanesActive(false);
        BeatClock.Instance?.StopClock();

        float p1Acc = p1Total > 0 ? (float)p1Hits / p1Total : 0f;
        float p2Acc = p2Total > 0 ? (float)p2Hits / p2Total : 0f;

        string winner = "";
        if (p1Acc > p2Acc + 0.01f)
        {
            winner = "P1";
            p2Lives = Mathf.Max(0, p2Lives - 1);
            currentArena = Mathf.Min(currentArena + 1, maxArenas);
            p1Character?.PlayWin();
            p2Character?.PlayLose();
        }
        else if (p2Acc > p1Acc + 0.01f)
        {
            winner = "P2";
            p1Lives = Mathf.Max(0, p1Lives - 1);
            currentArena = Mathf.Max(1, currentArena - 1);
            p2Character?.PlayWin();
            p1Character?.PlayLose();
        }
        else
        {
            winner = "REMIS";
        }

        RefreshLifeIcons();

        // Koniec meczu?
        if (p1Lives <= 0 || p2Lives <= 0)
        {
            string champ = p1Lives > 0 ? "GRACZ 1" : "GRACZ 2";
            ShowRoundOver($"{champ} WYGRYWA MECZ!", $"P1: {Mathf.RoundToInt(p1Acc*100)}%  |  P2: {Mathf.RoundToInt(p2Acc*100)}%", true);
        }
        else
        {
            string winText = winner == "REMIS" ? "REMIS!" : $"GRACZ {(winner=="P1"?"1":"2")} WYGRYWA RUNDĘ!";
            ShowRoundOver(winText, $"P1: {Mathf.RoundToInt(p1Acc*100)}%  |  P2: {Mathf.RoundToInt(p2Acc*100)}%", false);
            currentRound++;
        }
    }

    void ShowRoundOver(string title, string sub, bool isFinal)
    {
        if (roundOverPanel == null) return;
        roundOverPanel.SetActive(true);
        if (roundOverText) roundOverText.text = title;
        if (roundOverSub) roundOverSub.text = sub;
    }

    public void OnNextRoundButton()
    {
        if (p1Lives <= 0 || p2Lives <= 0)
        {
            p1Lives = maxLives;
            p2Lives = maxLives;
            currentArena = 1;
            currentRound = 1;
        }
        StartCoroutine(StartRound());
    }

    // ──────────────────────────────────────
    // REJESTRACJA TRAFIEŃ
    // ──────────────────────────────────────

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

    // ──────────────────────────────────────
    // UI HELPERS
    // ──────────────────────────────────────

    void UpdateRoundUI()
    {
        if (roundLabel) roundLabel.text = "RUNDA " + currentRound;
        if (arenaLabel) arenaLabel.text = "ARENA " + currentArena + " / " + maxArenas;
    }

    void UpdateAccBars()
    {
        float p1Acc = p1Total > 0 ? (float)p1Hits / p1Total : 0.5f;
        float p2Acc = p2Total > 0 ? (float)p2Hits / p2Total : 0.5f;
        float total = p1Acc + p2Acc;
        if (total < 0.01f) total = 1f;

        if (p1AccBar) p1AccBar.fillAmount = p1Acc / total;
        if (p2AccBar) p2AccBar.fillAmount = p2Acc / total;
        if (p1AccLabel) p1AccLabel.text = Mathf.RoundToInt(p1Acc * 100) + "%";
        if (p2AccLabel) p2AccLabel.text = Mathf.RoundToInt(p2Acc * 100) + "%";
    }

    void RefreshLifeIcons()
    {
        for (int i = 0; i < p1LifeIcons.Length; i++)
            p1LifeIcons[i]?.SetActive(i < p1Lives);
        for (int i = 0; i < p2LifeIcons.Length; i++)
            p2LifeIcons[i]?.SetActive(i < p2Lives);
    }

    void SetAllLanesActive(bool active)
    {
        foreach (var l in p1Lanes) l?.SetActive(active);
        foreach (var l in p2Lanes) l?.SetActive(active);
    }

    void ShowMessage(string msg)
    {
        if (messageLabel) messageLabel.text = msg;
    }
}
