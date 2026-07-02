using System;
using System.Numerics;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Game;
using Dalamud.Game.Config;
using Lumina.Excel.Sheets;

namespace AutoCutsceneVoice.Windows;

public class MainWindow : Window, IDisposable
{
    private enum DutyKind
    {
        Trial,
        Raid,
        AllianceRaid,
        UltimateRaid,
        ChaoticAllianceRaid
    }

    private enum CutsceneVoiceLanguage : uint
    {
        Japanese = 0,
        English = 1,
        German = 2,
        French = 3,
        MatchClientLanguage = uint.MaxValue
    }

    private sealed record DutyInfo
    (
        uint ContentFinderConditionId,
        uint TerritoryTypeId,
        string Name,
        string ContentTypeName,
        DutyKind Kind,
        byte LevelRequired,
        ushort ItemLevelRequired
    );

    private readonly Plugin plugin;
    private List<DutyInfo>? trialAndRaidDuties;
    private int selectedDutyIndex = 0;

    // We give this window a hidden ID using ##.
    // The user will see "My Amazing Window" as window title,
    // but for ImGui the ID is "My Amazing Window##With a hidden ID"
    public MainWindow(Plugin plugin, string goatImagePath)
        : base("AutoLanguage", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(375, 330),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };

        this.plugin = plugin;
    }

    public void Dispose() { }

    public override void Draw()
    {
        if (!Plugin.GameConfig.TryGet(SystemConfigOption.CutsceneMovieVoice, out uint currentRawValue))
        {
            ImGui.Text("Couldn't read cutscene language");
            return;
        }

        var currentLanguage = (CutsceneVoiceLanguage)currentRawValue;
        var currentLabel = GetCutsceneVoiceLanguageName(currentLanguage);

        ImGui.Text($"Current language: {currentLabel}");

        ImGui.Separator();

        if(ImGui.BeginCombo("Default Cutscene Voice Language", currentLabel))
        {
            DrawCutsceneVoiceOption(CutsceneVoiceLanguage.Japanese, currentLanguage);
            DrawCutsceneVoiceOption(CutsceneVoiceLanguage.English, currentLanguage);
            DrawCutsceneVoiceOption(CutsceneVoiceLanguage.German, currentLanguage);
            DrawCutsceneVoiceOption(CutsceneVoiceLanguage.French, currentLanguage);
            DrawCutsceneVoiceOption(CutsceneVoiceLanguage.MatchClientLanguage, currentLanguage);

            ImGui.EndCombo();
        }

        ImGui.Spacing();

        // Normally a BeginChild() would have to be followed by an unconditional EndChild(),
        // ImRaii takes care of this after the scope ends.
        // This works for all ImGui functions that require specific handling, examples are BeginTable() or Indent().
        using (var child = ImRaii.Child("SomeChildWithAScrollbar", Vector2.Zero, true))
        {
            // Check if this child is drawing
            if (child.Success)
            {
                // Example for querying Lumina, getting the name of our current area.
                var territoryId = Plugin.ClientState.TerritoryType;
                if (Plugin.DataManager.GetExcelSheet<TerritoryType>().TryGetRow(territoryId, out var territoryRow))
                {
                    ImGui.Text($"Current location:");
                    ImGui.SameLine(120 * ImGuiHelpers.GlobalScale);
                    ImGui.Text(territoryRow.PlaceName.Value.Name.ToString());
                }
                else
                {
                    ImGui.Text("Invalid territory.");
                }

                ImGui.Separator();
                // Duties
                this.trialAndRaidDuties ??= GetTrialAndRaidDuties();

                if(this.trialAndRaidDuties.Count == 0)
                {
                    ImGui.Text("Trials or raids not found.");
                    return;
                }

                if(this.selectedDutyIndex < 0 || this.selectedDutyIndex >= this.trialAndRaidDuties.Count)
                {
                    this.selectedDutyIndex = 0;
                }

                var selectedDuty = this.trialAndRaidDuties[this.selectedDutyIndex];
                if (ImGui.BeginCombo("Trial/Raid", selectedDuty.Name))
                {
                    for(var i = 0; i < this.trialAndRaidDuties.Count; i++)
                    {
                        var duty = this.trialAndRaidDuties[i];
                        var isSelected = i == this.selectedDutyIndex;

                        if(ImGui.Selectable($"{duty.Name}##{duty.ContentFinderConditionId}", isSelected))
                        {
                            this.selectedDutyIndex = i;
                        }

                        if (isSelected)
                        {
                            ImGui.SetItemDefaultFocus();
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.Separator();

                selectedDuty = this.trialAndRaidDuties[this.selectedDutyIndex];

                ImGui.Text($"Selected: {selectedDuty.Name}");

                var hasManualLanguage = HasManualVoiceLanguageForDuty(selectedDuty);
                var effectiveLanguageRaw = GetVoiceLanguageForDuty(selectedDuty);
                var effectiveLanguage = (CutsceneVoiceLanguage)effectiveLanguageRaw;
                var effectiveLabel = GetCutsceneVoiceLanguageName(effectiveLanguage);

                ImGui.Text($"Voice language for this duty: {effectiveLabel}");

                if (!hasManualLanguage)
                {
                    ImGui.TextDisabled("This duty is using the default language.");
                }
                else
                {
                    ImGui.TextDisabled("This duty has a manually saved language.");
                }

                if(ImGui.BeginCombo("Duty Voice Language", effectiveLabel))
                {
                    DrawDutyVoiceOption(selectedDuty, CutsceneVoiceLanguage.Japanese, effectiveLanguage);
                    DrawDutyVoiceOption(selectedDuty, CutsceneVoiceLanguage.English, effectiveLanguage);
                    DrawDutyVoiceOption(selectedDuty, CutsceneVoiceLanguage.German, effectiveLanguage);
                    DrawDutyVoiceOption(selectedDuty, CutsceneVoiceLanguage.French, effectiveLanguage);
                    DrawDutyVoiceOption(selectedDuty, CutsceneVoiceLanguage.MatchClientLanguage, effectiveLanguage);

                    ImGui.EndCombo();
                }

                if (hasManualLanguage)
                {
                    if(ImGui.Button("Use default global language"))
                    {
                        RemoveVoiceLanguageForDuty(selectedDuty);
                    }
                }
            }
        }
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

    private bool HasManualVoiceLanguageForDuty(DutyInfo duty)
    {
        return this.plugin.Configuration.DutyVoiceLanguages.ContainsKey(duty.ContentFinderConditionId);
    }

    private void SaveVoiceLanguageForDuty(DutyInfo duty, CutsceneVoiceLanguage language)
    {
        var rawValue = (uint)language;

        this.plugin.Configuration.DutyVoiceLanguages[duty.ContentFinderConditionId] = rawValue;
        this.plugin.Configuration.Save();
    }

    private void RemoveVoiceLanguageForDuty(DutyInfo duty)
    {
        if (this.plugin.Configuration.DutyVoiceLanguages.Remove(duty.ContentFinderConditionId))
        {
            this.plugin.Configuration.Save();
        }
    }

    private void DrawDutyVoiceOption(
        DutyInfo duty,
        CutsceneVoiceLanguage option,
        CutsceneVoiceLanguage currentLanguage)
    {
        var isSelected = option == currentLanguage;
        var label = GetCutsceneVoiceLanguageName(option);

        if(ImGui.Selectable($"{label}##duty-{duty.ContentFinderConditionId}-{(uint)option}", isSelected))
        {
            SaveVoiceLanguageForDuty(duty,option);
        }

        if (isSelected)
        {
            ImGui.SetItemDefaultFocus();
        }
    }

    private void DrawCutsceneVoiceOption(
        CutsceneVoiceLanguage option,
        CutsceneVoiceLanguage currentLanguage)
    {
        var isSelected = option == currentLanguage;
        var label = GetCutsceneVoiceLanguageName(option);

        if(ImGui.Selectable(label, isSelected))
        {
            var rawValue = (uint)option;

            Plugin.GameConfig.Set(SystemConfigOption.CutsceneMovieVoice, (uint)option);

            this.plugin.Configuration.DefaultCutsceneVoiceLanguage = rawValue;
            this.plugin.Configuration.Save();
        }

        if (isSelected)
        {
            ImGui.SetItemDefaultFocus();
        }
    }
    
    private static string GetCutsceneVoiceLanguageName(CutsceneVoiceLanguage language)
    {
        return language switch
        {
            CutsceneVoiceLanguage.Japanese => "Japanese",
            CutsceneVoiceLanguage.English => "English",
            CutsceneVoiceLanguage.German => "German",
            CutsceneVoiceLanguage.French => "French",
            CutsceneVoiceLanguage.MatchClientLanguage => "Match Client Language",
            _ => $"Unknown ({(uint)language})"
        };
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
            })
            .ToList();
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
