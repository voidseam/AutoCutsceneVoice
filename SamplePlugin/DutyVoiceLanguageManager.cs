using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game;
using Dalamud.Game.Config;
using Lumina.Excel.Sheets;

namespace AutoCutsceneVoice;

internal sealed class DutyVoiceLanguageManager : IDisposable
{
    private enum DutyKind
    {
        Trial,
        Raid,
        AllianceRaid,
        UltimateRaid,
        ChaoticAllianceRaid
    }

    private sealed record DutyInfo(
        uint ContentFinderConditionId,
        uint TerritoryTypeId,
        string Name,
        string ContentTypeName,
        DutyKind Kind,
        byte LevelRequired,
        ushort ItemLevelRequired
    );

    private readonly Plugin plugin;
    private readonly List<DutyInfo> trialAndRaidDuties;

    private uint? activeDutyContentFinderConditionId;

    public DutyVoiceLanguageManager(Plugin plugin)
    {
        this.plugin = plugin;
        this.trialAndRaidDuties = GetTrialAndRaidDuties();

        Plugin.ClientState.TerritoryChanged += this.OnTerritoryChanged;

        this.EvaluateTerritory(Plugin.ClientState.TerritoryType);
    }

    public void Dispose()
    {
        Plugin.ClientState.TerritoryChanged -= this.OnTerritoryChanged;

        this.RestoreDefaultVoiceLanguage();
    }

    private void OnTerritoryChanged(uint territoryTypeId)
    {
        this.EvaluateTerritory(territoryTypeId);
    }

    private void EvaluateTerritory(uint territoryTypeId)
    {
        if (!this.plugin.Configuration.AutoChangeCutsceneVoiceLanguage)
        {
            this.RestoreDefaultVoiceLanguage();
            return;
        }

        var currentDuty = this.FindDutyByTerritoryTypeId(territoryTypeId);

        if(currentDuty is null)
        {
            // When user is no longer in a duty, set default language.
            this.RestoreDefaultVoiceLanguage();
            return;
        }

        var languageToApply = this.GetVoiceLanguageForDuty(currentDuty);

        this.ApplyVoiceLanguage(languageToApply);

        this.activeDutyContentFinderConditionId = currentDuty.ContentFinderConditionId;
    }

    private DutyInfo? FindDutyByTerritoryTypeId(uint territoryTypeId)
    {
        return this.trialAndRaidDuties.FirstOrDefault(
            duty => duty.TerritoryTypeId == territoryTypeId);
    }

    private uint GetVoiceLanguageForDuty(DutyInfo duty)
    {
        if(this.plugin.Configuration.DutyVoiceLanguages.TryGetValue(
            duty.ContentFinderConditionId, out var savedLanguage))
        {
            return savedLanguage;
        }

        return this.plugin.Configuration.DefaultCutsceneVoiceLanguage;
    }

    private void RestoreDefaultVoiceLanguage()
    {
        if(this.activeDutyContentFinderConditionId is null) return;

        this.ApplyVoiceLanguage(this.plugin.Configuration.DefaultCutsceneVoiceLanguage);
        this.activeDutyContentFinderConditionId = null;
    }

    private void ApplyVoiceLanguage(uint rawLanguage)
    {
        Plugin.GameConfig.Set(SystemConfigOption.CutsceneMovieVoice, rawLanguage);
    }

    private static List<DutyInfo> GetTrialAndRaidDuties()
    {
        var sheet = Plugin.DataManager.GetExcelSheet<ContentFinderCondition>(ClientLanguage.English);

        return sheet
            .Where(IsTrialOrRaid)
            .Where(duty => duty.TerritoryType.RowId != 0)
            .OrderBy(duty => duty.ClassJobLevelRequired)
            .ThenBy(duty => duty.SortKey)
            .Select(duty =>
            {
                var kind = GetDutyKind(duty)!.Value;

                return new DutyInfo(
                    ContentFinderConditionId: duty.RowId,
                    TerritoryTypeId: duty.TerritoryType.RowId,
                    Name: duty.Name.ToString(),
                    ContentTypeName: duty.ContentType.Value.Name.ToString(),
                    Kind: kind,
                    LevelRequired: duty.ClassJobLevelRequired,
                    ItemLevelRequired: duty.ItemLevelRequired
                );
            }).ToList();
    }

    private static bool IsTrialOrRaid(ContentFinderCondition duty)
    {
        return GetDutyKind(duty) is not null;
    }

    private static DutyKind? GetDutyKind(ContentFinderCondition duty)
    {
        var contentTypeName = duty.ContentType.Value.Name.ToString();

        if (contentTypeName.Contains("Chaotic Alliance Raid", StringComparison.OrdinalIgnoreCase))
            return DutyKind.ChaoticAllianceRaid;

        if (contentTypeName.Contains("Ultimate Raid", StringComparison.OrdinalIgnoreCase))
            return DutyKind.UltimateRaid;

        if (contentTypeName.Contains("Trial", StringComparison.OrdinalIgnoreCase))
            return DutyKind.Trial;

        if (duty.AllianceRoulette)
            return DutyKind.AllianceRaid;

        if (contentTypeName.Contains("Raid", StringComparison.OrdinalIgnoreCase))
            return DutyKind.Raid;

        return null;
    }
}
