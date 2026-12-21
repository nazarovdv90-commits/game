using UnityEngine;

namespace DalnyRubezh
{
    /// <summary>Авто-запуск: достаточно открыть ЛЮБУЮ сцену и нажать Play.</summary>
    public static class PrototypeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
#if UNITY_2023_1_OR_NEWER
            if (Object.FindAnyObjectByType<GameController>() != null) return;
#else
            if (Object.FindObjectOfType<GameController>() != null) return;
#endif
            Application.targetFrameRate=60; var go = new GameObject("Stoyanka_Prototype");
            go.AddComponent<GameController>();
            go.AddComponent<GameHud>(); go.AddComponent<ValleySound>();
        }
    }
}
