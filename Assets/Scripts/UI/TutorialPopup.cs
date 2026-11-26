using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Full-screen tutorial pop-up. Freezes the game (time scale 0, player input off, cursor free)
/// while it is open and restores everything when the player presses Close.
/// </summary>
/// <remarks>
/// Lives on the TutorialPopup prefab. <see cref="TutorialTrigger"/> spawns one on demand when the
/// scene has none, so scenes don't need to place it by hand. If a second tutorial fires while one
/// is open it is queued and shown after the first is closed.
/// </remarks>
public class TutorialPopup : MonoBehaviour
{
    public static TutorialPopup Instance { get; private set; }

    /// <summary>True while a tutorial pop-up is on screen. Other menus check this to stay closed.</summary>
    public static bool IsOpen => Instance != null && Instance.isShowing;

    [SerializeField] private Canvas canvas;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Button closeButton;

    private readonly Queue<(string title, string body)> pending = new();
    private bool isShowing;
    private float previousTimeScale = 1f;
    private CursorLockMode previousLockState;
    private bool previousCursorVisible;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        closeButton.onClick.AddListener(Close);
        canvas.enabled = false;
        EnsureEventSystem();
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        // Never leave the game frozen if the pop-up goes away while open (e.g. a scene change).
        if (isShowing) Unfreeze();
        Instance = null;
    }

    private void Update()
    {
        if (!isShowing) return;

        // Another menu closing underneath us may have re-locked the cursor; keep it usable.
        if (Cursor.lockState == CursorLockMode.Locked || !Cursor.visible)
        {
            Cursor.lockState = CursorLockMode.Confined;
            Cursor.visible = true;
        }

        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
        {
            Close();
        }
    }

    /// <summary>Show a tutorial. Queued if another one is already open.</summary>
    public void Show(string title, string body)
    {
        if (isShowing)
        {
            pending.Enqueue((title, body));
            return;
        }

        titleText.text = title;
        bodyText.text = body;
        canvas.enabled = true;
        isShowing = true;
        Freeze();
    }

    /// <summary>Close the current tutorial, then show the next queued one if any.</summary>
    public void Close()
    {
        if (!isShowing) return;

        if (pending.Count > 0)
        {
            // Stay frozen and just swap the text.
            var (title, body) = pending.Dequeue();
            titleText.text = title;
            bodyText.text = body;
            return;
        }

        canvas.enabled = false;
        isShowing = false;
        Unfreeze();
    }

    private void Freeze()
    {
        previousTimeScale = Time.timeScale;
        previousLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;
        if (PlayerInput.Instance != null) PlayerInput.Instance.DebugToggleInput(true);
        if (ObjectPlacer.Instance != null) ObjectPlacer.Instance.ExitPlacementMode();
    }

    private void Unfreeze()
    {
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousLockState;
        Cursor.visible = previousCursorVisible;
        if (PlayerInput.Instance != null) PlayerInput.Instance.DebugToggleInput(false);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;

        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
    }
}
