using Dalamud.Configuration;

namespace AutoCutsceneVoice;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;
    public uint DefaultCutsceneVoiceLanguage { get; set; } = VoiceLanguages.MatchClient;

    // Key: ContentFinderConditionId
    // Value: voice language per duty
    public Dictionary<uint, uint> DutyVoiceLanguages { get; set; } = new();

    public bool AutoChangeCutsceneVoiceLanguage { get; set; } = true;

    // Tema de colores de las ventanas (nombre de ThemePresets).
    public string ThemeName { get; set; } = Windows.ThemePresets.Default.Name;

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
