using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using Image = UnityEngine.UI.Image;

[System.Serializable]
public class TutorialPage
{
    [TextArea(2, 4)] public string text;
    public Sprite[] frames;
    public float frameInterval = 0.3f;
}

public class MinigameTutorial : MonoBehaviour
{
    public GameObject tutorialPanel;
    public TMP_Text tutorialText;
    public Image pageImage;
    public Button nextButton;
    public TMP_Text nextButtonText;
    public string nextLabel = "다음";
    public string startLabel = "시작!";

    public TutorialPage[] pages;

    [Header("튜토리얼이 끝날 때까지 꺼둘 것")]
    public Behaviour[] disableUntilDone;
    public GameObject[] hideUntilDone;

    public UnityEvent onFinished;

    private int index = 0;
    private Coroutine animRoutine;

    void Awake()
    {
        foreach (Behaviour b in disableUntilDone) if (b != null) b.enabled = false;
        foreach (GameObject g in hideUntilDone) if (g != null) g.SetActive(false);
    }

    void Start()
    {
        if (pages == null || pages.Length == 0)
        {
            Finish();
            return;
        }
        tutorialPanel.SetActive(true);
        tutorialPanel.transform.SetAsLastSibling();
        nextButton.onClick.AddListener(Next);
        ShowPage(0);
    }

    void ShowPage(int i)
    {
        index = i;
        TutorialPage page = pages[i];
        tutorialText.text = page.text;

        if (animRoutine != null) StopCoroutine(animRoutine);
        bool hasFrames = pageImage != null && page.frames != null && page.frames.Length > 0;
        if (pageImage != null) pageImage.gameObject.SetActive(hasFrames);
        if (hasFrames) animRoutine = StartCoroutine(Animate(page));

        if (nextButtonText != null)
            nextButtonText.text = i == pages.Length - 1 ? startLabel : nextLabel;
    }

    IEnumerator Animate(TutorialPage page)
    {
        int frame = 0;
        while (true)
        {
            pageImage.sprite = page.frames[frame];
            frame = (frame + 1) % page.frames.Length;
            yield return new WaitForSecondsRealtime(page.frameInterval);
        }
    }

    public void Next()
    {
        if (index + 1 >= pages.Length) Finish();
        else ShowPage(index + 1);
    }

    void Finish()
    {
        if (animRoutine != null) StopCoroutine(animRoutine);
        nextButton.onClick.RemoveListener(Next);
        tutorialPanel.SetActive(false);
        foreach (Behaviour b in disableUntilDone) if (b != null) b.enabled = true;
        foreach (GameObject g in hideUntilDone) if (g != null) g.SetActive(true);
        onFinished?.Invoke();
    }
}