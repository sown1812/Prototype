using UnityEditor;

namespace Game.EditorTools
{
    /// <summary>
    /// Trạng thái trận (TftMatch, TftPlayer...) là C# thuần, không sống sót qua domain reload.
    /// Recompile giữa lúc Play sẽ làm mất state và Update ném NullReferenceException mỗi frame,
    /// nên ép Unity chờ thoát Play mode rồi mới recompile.
    /// </summary>
    [InitializeOnLoad]
    internal static class PlayModeRecompileGuard
    {
        private const string Key = "ScriptCompilationDuringPlay";
        private const int RecompileAfterFinishedPlaying = 1;

        static PlayModeRecompileGuard()
        {
            if (EditorPrefs.GetInt(Key, 0) == 0) EditorPrefs.SetInt(Key, RecompileAfterFinishedPlaying);
        }
    }
}
