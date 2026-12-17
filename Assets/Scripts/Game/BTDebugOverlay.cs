using BT;
using UnityEngine;

/// <summary>Menampilkan Behaviour Tree NPC terdekat secara real-time (tekan F1 untuk on/off).</summary>
public class BTDebugOverlay : MonoBehaviour
{
    public bool visible = true;

    private EnemyBase target;
    private PlayerController player;
    private GUIStyle style;
    private float pickTimer;
    private float y;

    private void Start()
    {
        visible = false;   // sembunyi saat mulai; tekan F1 untuk menampilkan
        player = FindFirstObjectByType<PlayerController>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) visible = !visible;

        pickTimer -= Time.deltaTime;
        if (pickTimer > 0f) return;
        pickTimer = 0.3f;

        target = null;
        float best = float.MaxValue;
        foreach (var e in AlarmSystem.All)
        {
            if (e == null || e.IsDead) continue;
            float d = (e.transform.position - player.transform.position).sqrMagnitude;
            if (d < best) { best = d; target = e; }
        }
    }

    private int Count(Node n)
    {
        int c = 1;
        foreach (var ch in n.Children) c += Count(ch);
        return c;
    }

    private void OnGUI()
    {
        if (!visible || target == null || target.Root == null) return;
        style ??= new GUIStyle(GUI.skin.label) { fontSize = 12 };

        float w = 330f, h = Count(target.Root) * 17f + 48f;
        float x = Screen.width - w - 12f;
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(x, 12f, w, h), Texture2D.whiteTexture);
        GUI.color = old;

        style.normal.textColor = new Color(1f, 0.85f, 0.4f);
        GUI.Label(new Rect(x + 8f, 14f, w, 20f), "BEHAVIOUR TREE: " + target.displayName + " (NPC terdekat)");
        y = 34f;
        DrawNode(target.Root, x + 8f);
    }

    private void DrawNode(Node n, float x)
    {
        bool active = n.LastTickFrame >= Time.frameCount - 1;
        Color c = Color.gray;
        string state = "";
        if (active)
        {
            switch (n.LastState)
            {
                case NodeState.Running: c = new Color(1f, 0.9f, 0.2f); state = "  RUN"; break;
                case NodeState.Success: c = new Color(0.4f, 1f, 0.5f); state = "  OK"; break;
                default: c = new Color(1f, 0.4f, 0.4f); state = "  FAIL"; break;
            }
        }
        style.normal.textColor = c;
        GUI.Label(new Rect(x, y, 330f, 18f), "[" + n.Kind + "] " + n.Name + state, style);
        y += 17f;
        foreach (var ch in n.Children) DrawNode(ch, x + 14f);
    }
}
