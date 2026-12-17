using System.Collections;
using UnityEngine;
using TMPro;

public class GameResultManager : MonoBehaviour
{
    [Header("연결")]
    public BreathingManager breathingManager;
    public GameObject resultUI;
    public GameObject gameUI;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI rewardText;
    public GameObject returnButton;

    [Header("풍선 날아가기")]
    public RectTransform balloon;
    public float balloonFlyDuration = 2.5f;
    public float balloonFlyDistance = 1400f;

    [Header("구역")]
    [SerializeField] private int zoneId = 0;

    [Header("결과 표시 간격")]
    [SerializeField, Min(0f)] private float revealInterval = 0.35f;

    private bool gameOver = false;
    private bool isLeaving = false;
    private bool success = false;
    private bool forceSuccess = false;

    void Update()
    {
        if (gameOver) return;

#if UNITY_EDITOR
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard != null && keyboard.sKey.wasPressedThisFrame)
        {
            forceSuccess = true;
            EndGame();
            return;
        }
#endif

        if (breathingManager.IsMissionSuccess() || breathingManager.IsGameOver())
            EndGame();
    }

    void EndGame()
    {
        gameOver = true;
        gameUI.SetActive(false);
        resultUI.SetActive(true);
        resultUI.transform.SetAsLastSibling();
        GameAudio.PlayBigSuccess();

        float goal = breathingManager.GetSuccessDuration();
        success = forceSuccess || breathingManager.IsMissionSuccess();
        float sessionBest = forceSuccess ? goal : breathingManager.GetSessionBest();

        double? healthAccuracy = HealthScoreRules.BreathingAccuracy(sessionBest, goal);

        SaveOutcome outcome = DataManager.Instance.SaveResult(new MinigameResult
        {
            gameId = "breathing",
            zoneId = zoneId,
            success = success,
            score = sessionBest,
            playSeconds = breathingManager.GetPlaySeconds(),
            hasHealthAccuracy = healthAccuracy.HasValue,
            healthAccuracy = (float)(healthAccuracy ?? 0d),
            allowBonus = false
        });

        resultText.text = success
            ? $"미션 성공!\n이번 기록: {sessionBest:F1}초 / 목표: {goal:F1}초"
            : $"아쉬워요!\n이번 기록: {sessionBest:F1}초 / 목표: {goal:F1}초";

        if (outcome.total == 0)
            rewardText.text = "보상: 없음\n다시 도전해 보세요!";
        else if (outcome.bonus > 0)
            rewardText.text = $"기본보상: {outcome.baseReward} 포인트\n추가보상: +{outcome.bonus} 포인트";
        else
            rewardText.text = $"기본보상: {outcome.baseReward} 포인트";

        returnButton.SetActive(false);
        StartCoroutine(RevealResult());
    }

    private IEnumerator RevealResult()
    {
        resultText.gameObject.SetActive(false);
        rewardText.gameObject.SetActive(false);

        yield return new WaitForSecondsRealtime(revealInterval);
        resultText.gameObject.SetActive(true);

        yield return new WaitForSecondsRealtime(revealInterval);
        rewardText.gameObject.SetActive(true);

        yield return new WaitForSecondsRealtime(revealInterval);
        returnButton.SetActive(true);
    }

    public void ReturnToVillage()
    {
        if (isLeaving) return;
        isLeaving = true;

        if (success && balloon != null)
            StartCoroutine(FlyAndLeave());
        else
            LoadVillage();
    }

    private IEnumerator FlyAndLeave()
    {
        returnButton.SetActive(false);
        resultText.gameObject.SetActive(false);
        rewardText.gameObject.SetActive(false);

        balloon.SetAsLastSibling();
        Vector2 startPos = balloon.anchoredPosition;
        Vector2 endPos = startPos + new Vector2(0f, balloonFlyDistance);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / balloonFlyDuration;
            float eased = t * t;
            float sway = Mathf.Sin(t * Mathf.PI * 3f) * 30f;
            balloon.anchoredPosition = Vector2.Lerp(startPos, endPos, eased) + new Vector2(sway, 0f);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.3f);
        LoadVillage();
    }

    private void LoadVillage()
    {
        Time.timeScale = 1f;
        if (SceneLoader.Instance == null)
        {
            Debug.LogError("SceneLoader.Instance가 없습니다. CoreGameplay 씬에서 시작했는지 확인해 주세요.");
            return;
        }
        SceneLoader.Instance.LoadScene("CoreGameplay");
    }

    public void RestartGame()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
}