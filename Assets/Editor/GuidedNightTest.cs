using UnityEngine;
using Torchlight;

internal static class GuidedNightTest
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartOnce()
    {
        const string request = "Temp/StartGuidedNightOnce";
        if (Application.isBatchMode || !System.IO.File.Exists(request)) return;
        var game = Object.FindAnyObjectByType<GameManager>();
        if (!game) return;
        System.IO.File.Delete(request);
        game.number = 1;
        game.Preview();
        game.StartGuide();
    }
}
