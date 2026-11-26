using System.Collections.Generic;
using SIGGD.Save;
using SIGGD.Save.Modules;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Trigger volume that shows a tutorial pop-up the first time the player walks into it.
/// Once shown it never fires again in this run, including after a save and reload.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TutorialTrigger : MonoBehaviour
{
    [Tooltip("Unique ID used to remember that this tutorial was seen. Leave empty to use the scene name + hierarchy path, " +
             "which changes if you rename or move the object.")]
    [SerializeField] private string tutorialId;

    [SerializeField] private string title = "Tutorial";

    [TextArea(4, 12)]
    [SerializeField] private string body;

    [Tooltip("Spawned if the scene does not already contain a TutorialPopup.")]
    [SerializeField] private TutorialPopup popupPrefab;

    // Fallback for when no SaveManager / module is around (e.g. a test scene).
    private static readonly HashSet<string> seenThisSession = new();

    private bool fired;

    private string Id => string.IsNullOrEmpty(tutorialId) ? BuildFallbackId() : tutorialId;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Start()
    {
        if (SaveManager.Instance != null)
        {
            // Wait for this scene's save data so "already seen" reflects the loaded save.
            SaveManager.Instance.WhenGameplayReady(DisableIfSeen);
        }
        else
        {
            DisableIfSeen();
        }
    }

    private void DisableIfSeen()
    {
        if (this != null && HasBeenSeen()) gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (fired || !other.CompareTag("Player")) return;
        if (HasBeenSeen())
        {
            gameObject.SetActive(false);
            return;
        }

        fired = true;
        MarkSeen();

        var popup = TutorialPopup.Instance;
        if (popup == null)
        {
            if (popupPrefab == null)
            {
                Debug.LogError($"TutorialTrigger '{name}': no TutorialPopup in the scene and no popup prefab assigned.", this);
                return;
            }
            popup = Instantiate(popupPrefab);
        }

        popup.Show(title, body);
        gameObject.SetActive(false);
    }

    private static TutorialModule Module =>
        SaveManager.Instance != null ? SaveManager.Instance.Get<TutorialModule>() : null;

    private bool HasBeenSeen()
    {
        var module = Module;
        return module != null ? module.HasSeen(Id) : seenThisSession.Contains(Id);
    }

    private void MarkSeen()
    {
        var module = Module;
        if (module != null) module.MarkSeen(Id);
        else seenThisSession.Add(Id);
    }

    private string BuildFallbackId()
    {
        var path = name;
        for (var t = transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
        return gameObject.scene.name + "/" + path;
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.35f);
        if (box != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 1f);
            Gizmos.DrawWireCube(box.center, box.size);
            Gizmos.matrix = Matrix4x4.identity;
        }
        else
        {
            Gizmos.DrawWireSphere(transform.position, 1f);
        }
#if UNITY_EDITOR
        Handles.Label(transform.position + Vector3.up * 1.5f, "Tutorial: " + title);
#endif
    }
}
