namespace AutoCutsceneVoice;

// Los valores que usa el juego en su ajuste "Cutscene Audio".
public static class VoiceLanguages
{
    public const uint MatchClient = uint.MaxValue;

    public static readonly IReadOnlyList<uint> All = [0, 1, 2, 3, MatchClient];

    public static string Name(uint language) => language switch
    {
        0 => "Japanese",
        1 => "English",
        2 => "German",
        3 => "French",
        MatchClient => "Match client language",
        _ => $"Unknown ({language})",
    };
}
