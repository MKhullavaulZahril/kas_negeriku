using UnityEngine;

public class ExitZone : MonoBehaviour
{
    private void Start()
    {
        Vfx.Portal(transform, transform.position, new Color(0.3f, 0.9f, 1f));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerController>() != null)
            GameManager.Instance.ReachExit();
    }
}
