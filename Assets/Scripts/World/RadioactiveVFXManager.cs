using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.VFX;

public class RadioactiveVFXManager : MonoBehaviour
{
    public static RadioactiveVFXManager Instance;

    // How many seconds to wait after Player leaves radiation zone to deactivate the container
    [SerializeField]
    private int DISACTIVATE_WAIT_TIME = 3;

    [SerializeField]
    private float MAX_OPACITY = 0.7f;

    [SerializeField]
    private GameObject container; // container holds VFX, camera, and canvas
    [SerializeField]
    private Vector3 spawnLocation; // where container will spawn
    [SerializeField]
    private GameObject imageGameObject; // UI elemenet with render texture image
    [SerializeField]
    private GameObject VFXGameObject; // Game object with VFX component


    public Coroutine disableVFXCoroutine = null;

    private VisualEffect particlesVFX; // Particles VFX in container
    private RawImage renderImage; // Image with render texture inside canvas in container
    private bool initRequested = false; // Init() was called before Start() ran (player spawned inside a zone)

    private void Awake()
    {
        Instance = this;
        // Grabbed in Awake so Init() works even if a zone triggers before this Start runs.
        particlesVFX = VFXGameObject.GetComponent<VisualEffect>();
        renderImage = imageGameObject.GetComponent<RawImage>();
    }

    private void Start()
    {
        container.transform.position = spawnLocation;
        if (initRequested) return; // don't hide a container a zone already turned on
        container.SetActive(false);
        particlesVFX.Stop();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Show the container. Safe to call every time the player enters a zone: it cancels a pending
    /// hide and only (re)starts the particles if the container was hidden.
    /// </summary>
    public void Init()
    {
        initRequested = true;
        CancelStop();
        if (container.activeSelf) return;
        container.SetActive(true);
        particlesVFX.Play();
    }

    /// <summary>
    /// Update the opacity of the render texture canvas based on percent
    /// </summary>
    /// <param name="percentage"></param>
    public void UpdateOpacity(float percentage)
    {
        if (IsRunning()) {
            Color c = renderImage.color;
            c.a = percentage * MAX_OPACITY;
            renderImage.color = c;
        }
    }

    // Disable container after radiation is 0 for some time
    private IEnumerator DisableVFX()
    {
        yield return new WaitForSeconds(DISACTIVATE_WAIT_TIME);
        particlesVFX.Stop();
        container.SetActive(false);
        disableVFXCoroutine = null;
    }

    public void StopAfterDelay()
    {
        // Only schedule a hide when there is something to hide. PlayerRadiation calls this every
        // frame while radiation is 0, which used to keep a hide timer running forever.
        if (disableVFXCoroutine == null && IsRunning())
        {
            disableVFXCoroutine = StartCoroutine(DisableVFX());
        }
    }

    public void CancelStop()
    {
        if (disableVFXCoroutine != null)
        {
            StopCoroutine(disableVFXCoroutine);
            disableVFXCoroutine = null;
        }
    }

    public bool IsRunning()
    {
        return container.activeSelf;
    }
}
