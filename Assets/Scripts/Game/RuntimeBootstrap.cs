using UnityEngine;

namespace EchoCardbox.Game
{
    public static class RuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindObjectOfType<ResonanceGame>() != null)
            {
                return;
            }
            GameObject root = new GameObject("ResonanceGame");
            root.AddComponent<ResonanceGame>();
        }
    }
}
