using System;
using Dalamud.Game.Config;

namespace AutoCutsceneVoice;

internal sealed class DutyVoiceLanguageManager : IDisposable
{
    private readonly Plugin plugin;
    private readonly DutyCatalog dutyCatalog;

    private uint? activeDutyContentFinderConditionId;
    
    public DutyVoiceLanguageManager(Plugin plugin, DutyCatalog dutyCatalog)
    {
        this.plugin = plugin;
        this.dutyCatalog = dutyCatalog;

        Plugin.ClientState.TerritoryChanged += OnTerritoryChanged;

        EvaluateTerritory(Plugin.ClientState.TerritoryType);
    }

    public void Dispose()
    {
        Plugin.ClientState.TerritoryChanged -= OnTerritoryChanged;

        RestoreDefaultVoiceLanguage();
    }

    private void OnTerritoryChanged(uint territoryTypeId)
    {
        EvaluateTerritory(territoryTypeId);
    }

    private void EvaluateTerritory(uint territoryTypeId)
    {
        if (!plugin.Configuration.AutoChangeCutsceneVoiceLanguage)
        {
            RestoreDefaultVoiceLanguage();
            return;
        }

        var currentDuty = dutyCatalog.FindByTerritoryTypeId(territoryTypeId);

        if(currentDuty is null)
        {
            // When user is no longer in a duty, set default language.
            RestoreDefaultVoiceLanguage();
            return;
        }

        var languageToApply = GetVoiceLanguageForDuty(currentDuty);

        ApplyVoiceLanguage(languageToApply);

        activeDutyContentFinderConditionId = currentDuty.ContentFinderConditionId;
    }

    private uint GetVoiceLanguageForDuty(DutyInfo duty)
    {
        if(plugin.Configuration.DutyVoiceLanguages.TryGetValue(
            duty.ContentFinderConditionId, out var savedLanguage))
        {
            return savedLanguage;
        }

        return plugin.Configuration.DefaultCutsceneVoiceLanguage;
    }

    private void RestoreDefaultVoiceLanguage()
    {
        if(activeDutyContentFinderConditionId is null) return;

        ApplyVoiceLanguage(plugin.Configuration.DefaultCutsceneVoiceLanguage);
        activeDutyContentFinderConditionId = null;
    }

    private void ApplyVoiceLanguage(uint rawLanguage)
    {
        Plugin.GameConfig.Set(SystemConfigOption.CutsceneMovieVoice, rawLanguage);
    }

}
