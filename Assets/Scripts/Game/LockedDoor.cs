using UnityEngine;

/// <summary>Gerbang terkunci. Terbuka (tenggelam ke lantai) jika pemain membawa kunci dan mendekat.</summary>
public class LockedDoor : MonoBehaviour
{
    public float openDepth = 5f;
    public float speed = 3f;
    public float openDistance = 8f;

    private Transform player;
    private Collider col;
    private Vector3 closedPos;
    private bool opening;

    public bool IsOpen { get { return opening; } }

    private void Start()
    {
        col = GetComponent<Collider>();
        closedPos = transform.position;
        player = FindFirstObjectByType<PlayerController>().transform;
    }

    private void Update()
    {
        if (!opening && GameManager.Instance.HasKey)
        {
            Vector3 a = player.position; a.y = 0f;
            Vector3 b = transform.position; b.y = 0f;
            if (Vector3.Distance(a, b) < openDistance)
            {
                opening = true;
                AudioManager.Play(Sfx.Door, transform.position, 1f);
                CameraFollow.Shake(0.15f, 0.8f);
                GameManager.Instance.Toast("Gerbang terbuka!");
            }
        }

        if (!opening) return;
        transform.position = Vector3.MoveTowards(transform.position, closedPos + Vector3.down * openDepth, speed * Time.deltaTime);
        if (col && transform.position.y < closedPos.y - 1.5f) col.enabled = false;
    }
}
