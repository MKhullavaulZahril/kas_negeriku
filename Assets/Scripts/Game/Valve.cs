using UnityEngine;

/// <summary>Katup: tekan E di dekatnya untuk memadamkan semua semburan api selama beberapa detik.</summary>
public class Valve : MonoBehaviour
{
    public float suppressSeconds = 20f;
    public float interactRange = 3.4f;

    private Transform player, wheel;
    private float spinUntil;
    private GUIStyle style;

    private void Start()
    {
        player = FindFirstObjectByType<PlayerController>().transform;
        wheel = transform.Find("Wheel");
        FlameJet.SuppressUntil = 0f;
    }

    private bool InRange()
    {
        Vector3 d = player.position - transform.position; d.y = 0f;
        return d.magnitude <= interactRange;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (wheel && Time.time < spinUntil) wheel.Rotate(0f, 220f * Time.deltaTime, 0f, Space.Self);

        if (InRange() && Input.GetKeyDown(KeyCode.E))
        {
            FlameJet.SuppressUntil = Time.time + suppressSeconds;
            AudioManager.Play(Sfx.Door, transform.position, 0.8f);
            spinUntil = Time.time + 2f;
            GameManager.Instance.Toast("Katup diputar! Semburan api padam selama " + suppressSeconds.ToString("0") + " detik.", 4f);
        }
    }

    private void OnGUI()
    {
        if (player == null || Event.current.type != EventType.Repaint) return;
        style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 15, fontStyle = FontStyle.Bold };

        if (Time.time < FlameJet.SuppressUntil)
        {
            style.normal.textColor = new Color(0.4f, 1f, 0.5f);
            GUI.Label(new Rect(Screen.width / 2f - 150, 118, 300, 24), "Api padam: " + (FlameJet.SuppressUntil - Time.time).ToString("0") + " dtk", style);
        }
        if (InRange() && Time.timeScale > 0f)
        {
            style.normal.textColor = Color.white;
            var r = new Rect(Screen.width / 2f - 130, Screen.height / 2f + 60f, 260, 30);
            var old = GUI.color; GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(r, "[E] Putar katup", style);
        }
    }
}
