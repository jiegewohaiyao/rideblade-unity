using UnityEngine;

public class GameManager : MonoBehaviour
{
    private float t;
    private Transform box;

    void Start()
    {
        var p = GameObject.Find("Player");
        if (p != null) box = p.transform;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (box != null)
        {
            box.Rotate(0f, 90f * Time.deltaTime, 0f);
            box.position = new Vector3(Mathf.Sin(t) * 3f, 1f, 0f);
        }
    }

    void OnGUI()
    {
        GUI.Label(new Rect(40f, 40f, 900f, 60f), "RideBlade Unity build OK  t=" + t.ToString("0.0"));
    }
}
