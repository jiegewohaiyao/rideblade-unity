using UnityEngine;

public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (GameObject.Find("GameRoot") != null) return;
        Application.targetFrameRate = 60;
        var root = new GameObject("GameRoot");
        root.AddComponent<GameManager>();
    }
}
