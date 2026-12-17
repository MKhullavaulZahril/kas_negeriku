using UnityEngine;

public class Rotator : MonoBehaviour
{
    public Vector3 degreesPerSecond = new Vector3(0f, 60f, 0f);
    private void Update() { transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self); }
}
