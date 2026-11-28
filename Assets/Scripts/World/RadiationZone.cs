using UnityEngine;

public class RadiationZone : MonoBehaviour
{
    [SerializeField] int zoneLevel = 0; // 0 is least dangerous, 4 is most

    public int ZoneLevel => zoneLevel;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerRadiation playerRadiation = other.gameObject.GetComponent<PlayerRadiation>();
            if (playerRadiation == null) return;
            playerRadiation.EnterZone(this);

            Debug.Log("player entered radiation zone");

            RadioactiveVFXManager.Instance?.Init();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerRadiation playerRadiation = other.gameObject.GetComponent<PlayerRadiation>();
            if (playerRadiation == null) return;
            playerRadiation.ExitZone(this);
            Debug.Log("player left radiation zone");
        }
    }

    private void OnDisable()
    {
        PlayerRadiation playerRadiation = PlayerID.Instance != null ? PlayerID.Instance.GetComponent<PlayerRadiation>() : null;
        playerRadiation?.ExitZone(this);
    }

    void OnDrawGizmos() // for editor visibility
    {
        Gizmos.color = Color.green;
        float radius = GetComponent<SphereCollider>().radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
        Gizmos.DrawSphere(transform.position, radius);
    }
}
