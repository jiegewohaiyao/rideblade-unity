using UnityEngine;

public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (GameObject.Find("GameRoot") != null) return;
        Application.targetFrameRate = 60;

        var root = new GameObject("GameRoot");

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.68f, 0.92f);
        camGo.transform.position = new Vector3(0f, 4f, -8f);
        camGo.transform.LookAt(new Vector3(0f, 1f, 0f));
        camGo.AddComponent<AudioListener>();
        camGo.transform.SetParent(root.transform);

        var lightGo = new GameObject("Sun");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        lightGo.transform.SetParent(root.transform);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.transform.localScale = new Vector3(30f, 1f, 30f);
        ground.transform.SetParent(root.transform);
        ground.GetComponent<Renderer>().material.color = new Color(0.35f, 0.55f, 0.3f);

        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "Player";
        box.transform.position = new Vector3(0f, 1f, 0f);
        box.transform.localScale = new Vector3(1f, 2f, 1f);
        box.GetComponent<Renderer>().material.color = new Color(0.85f, 0.65f, 0.2f);
        box.transform.SetParent(root.transform);

        root.AddComponent<GameManager>();
    }
}
