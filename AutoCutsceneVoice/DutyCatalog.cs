using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game;
using Lumina.Excel.Sheets;

namespace AutoCutsceneVoice;

public enum DutyKind
{
    Trial,
    Raid,
    AllianceRaid,
    UltimateRaid,
    ChaoticAllianceRaid
}

public sealed record DutyInfo
(
    uint ContentFinderConditionId,
    uint TerritoryTypeId,
    string Name,
    string ContentTypeName,
    DutyKind Kind,
    byte LevelRequired,
    ushort ItemLevelRequired
);

public sealed class DutyCatalog
{
    public IReadOnlyList<DutyInfo> Duties {get;}

    public DutyCatalog()
    {
        Duties = LoadTrialAndRaidDuties();
    }

    public DutyInfo? FindByTerritoryTypeId(uint territoryTypeId)
    {
        return Duties.FirstOrDefault(duty => duty.TerritoryTypeId == territoryTypeId);
    }

    private static List<DutyInfo> LoadTrialAndRaidDuties()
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
