using Dalamud.Configuration;
using System;
using System.Collections.Generic;

namespace AutoCutsceneVoice;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;
    public uint DefaultCutsceneVoiceLanguage { get; set; } = uint.MaxValue;

    // Key: ContentFinderConditionId
    // Value: voice language per duty
    public Dictionary<uint, uint> DutyVoiceLanguages {get; set; } = new();
    
    public bool AutoChangeCutsceneVoiceLanguage { get; set; } = true;

    public uint GetVoiceLanguageForDuty(uint contentFinderConditionId)
    {
        return DutyVoiceLanguages.TryGetValue(contentFinderConditionId, out var savedLanguage)
            ? savedLanguage
            : DefaultCutsceneVoiceLanguage;
    }

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
