using UnityEngine;

// 월드 프리팹에는 씬 UI 참조를 저장할 수 없으므로 팝업을 실행 시 연결한다.
[DisallowMultipleComponent]
[RequireComponent(typeof(UnityEngine.UI.Button))]
public sealed class WorldPopupButton : MonoBehaviour
{
    [SerializeField] private string popupPath = "StorePopupRoot";

    private UnityEngine.UI.Button button;
    private MinigamePopup popups;
    private GameObject window;

    private void Awake() => button = GetComponent<UnityEngine.UI.Button>();
    private void OnEnable()
    {
        if (button == null) button = GetComponent<UnityEngine.UI.Button>();
        button.onClick.AddListener(OpenPopup);
    }
    private void OnDisable() => button.onClick.RemoveListener(OpenPopup);

    // FloatingJoystick이 드래그와 탭을 구분한 후 호출한다.
    public bool TryInteract()
    {
        if (!isActiveAndEnabled || !button.IsActive() || !button.IsInteractable()) return false;
        button.onClick.Invoke();
        return true;
    }

    private void OpenPopup()
    {
        if (popups == null) popups = FindFirstObjectByType<MinigamePopup>();
        if (popups == null) return;
        if (window == null)
        {
            var target = popups.transform.Find(popupPath);
            if (target == null) return;
            window = target.gameObject;
        }
        popups.OpenWindow(window);
    }
}
