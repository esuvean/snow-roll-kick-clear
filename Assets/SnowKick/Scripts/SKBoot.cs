// 씬에 아무것도 없어도 플레이를 누르면 게임이 저절로 만들어져요.
using UnityEngine;

namespace SnowKick
{
    public static class SKBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SKGame.I == null && Object.FindFirstObjectByType<SKGame>() == null)
                new GameObject("SnowKick 게임").AddComponent<SKGame>();
        }
    }
}
