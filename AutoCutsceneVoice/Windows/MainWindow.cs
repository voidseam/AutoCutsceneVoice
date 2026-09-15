using System;
using System.Numerics;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Game.Config;

namespace AutoCutsceneVoice.Windows;

public class MainWindow : Window, IDisposable
{

    private enum CutsceneVoiceLanguage : uint
    {
        Japanese = 0,
        English = 1,
        German = 2,
        French = 3,
        MatchClientLanguage = uint.MaxValue
    }

    private readonly Plugin plugin;
    private readonly IReadOnlyList<DutyInfo> trialAndRaidDuties;
    private int selectedDutyIndex = 0;
    private string dutySearchText = string.Empty;

    public MainWindow(Plugin plugin, DutyCatalog dutyCatalog)
        : base("AutoCutsceneVoice", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(375, 330),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };

        this.plugin = plugin;
        this.trialAndRaidDuties = dutyCatalog.Duties;
    }

    public void Dispose() { }

    public override void Draw()
    {
        if (Plugin.GameConfig.TryGet(SystemConfigOption.CutsceneMovieVoice, out uint currentGameRawValue))
        {
            var currentGameLanguage = (CutsceneVoiceLanguage)currentGameRawValue;
            var currentGameLabel = GetCutsceneVoiceLanguageName(currentGameLanguage);

            ImGui.Text($"Current Cutscene Voice Language: {currentGameLabel}");
        }
        else
        {
            ImGui.Text("Couldn't read cutscene language");
        }

        var defaultRawValue = plugin.Configuration.DefaultCutsceneVoiceLanguage;
        var defaultLanguage = (CutsceneVoiceLanguage)defaultRawValue;
        var defaultLabel = GetCutsceneVoiceLanguageName(defaultLanguage);

        if(ImGui.BeginCombo("Default Cutscene Voice Language", defaultLabel))
        {
            DrawDefaultCutsceneVoiceOption(CutsceneVoiceLanguage.Japanese, defaultLanguage);
            DrawDefaultCutsceneVoiceOption(CutsceneVoiceLanguage.English, defaultLanguage);
            DrawDefaultCutsceneVoiceOption(CutsceneVoiceLanguage.German, defaultLanguage);
            DrawDefaultCutsceneVoiceOption(CutsceneVoiceLanguage.French, defaultLanguage);
            DrawDefaultCutsceneVoiceOption(CutsceneVoiceLanguage.MatchClientLanguage, defaultLanguage);

            ImGui.EndCombo();
        }

        ImGui.Spacing();

        var available = ImGui.GetContentRegionAvail();
        var spacing = ImGui.GetStyle().ItemSpacing.X;

        var leftWidth = 250 * ImGuiHelpers.GlobalScale;
        var rightWidth = available.X - leftWidth - spacing;

        if(trialAndRaidDuties.Count == 0)
        {
            ImGui.Text("Trials or raids not found.");
            return;
        }

        if(selectedDutyIndex < 0 || selectedDutyIndex >= trialAndRaidDuties.Count)
        {
            selectedDutyIndex = 0;
        }

        var selectedDuty = trialAndRaidDuties[selectedDutyIndex];

        using (var leftPanel = ImRaii.Child("LeftPanel", new Vector2(leftWidth, 0), true))
        {
            if (leftPanel.Success)
            {
                DrawDutyListPanel();
            }
        }

        ImGui.SameLine();

        using (var rightPanel = ImRaii.Child("RightPanel", new Vector2(rightWidth, 0), true))
        {
            if (rightPanel.Success)
            {
                selectedDuty = trialAndRaidDuties[selectedDutyIndex];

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

                ImGui.Separator();

                ImGui.Text("Duty Voice Language");
                ImGui.SetNextItemWidth(-1);

                if(ImGui.BeginCombo("##Duty Voice Language", effectiveLabel))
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

    private void DrawDutyListPanel()
    {
        if(trialAndRaidDuties.Count == 0)
        {
            ImGui.Text("Trials or raids not found.");
            return;
        }

        if(selectedDutyIndex < 0 || selectedDutyIndex >= trialAndRaidDuties.Count)
        {
            selectedDutyIndex = 0;
        }

        ImGui.Text("Search duty");

        ImGui.SetNextItemWidth(-1);
        ImGui.InputText("##DutySearch", ref dutySearchText, 128);

        ImGui.Spacing();

        using (var dutyListChild = ImRaii.Child("DutyListChild", new Vector2(0,0), true))
        {
            if(!dutyListChild.Success) return;

            var filteredDuties = trialAndRaidDuties
                .Select((duty, index) => new
                {
                    Duty = duty,
                    Index = index
                })
                .Where(item =>
                    string.IsNullOrWhiteSpace(dutySearchText) ||
                    item.Duty.Name.Contains(dutySearchText, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if(filteredDuties.Count == 0)
            {
                ImGui.TextDisabled("No duties found.");
                return;
            }

            foreach(var item in filteredDuties)
            {
                var duty = item.Duty;
                var originalIndex = item.Index;
                var isSelected = originalIndex == selectedDutyIndex;

                if(ImGui.Selectable(
                    $"{duty.Name}##duty-list-{duty.ContentFinderConditionId}",
                    isSelected))
                {
                    selectedDutyIndex = originalIndex;
                }

                if (isSelected)
                {
                    ImGui.SetItemDefaultFocus();
                }
            }
        }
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

    private bool HasManualVoiceLanguageForDuty(DutyInfo duty)
    {
        return plugin.Configuration.DutyVoiceLanguages.ContainsKey(duty.ContentFinderConditionId);
    }

    private void SaveVoiceLanguageForDuty(DutyInfo duty, CutsceneVoiceLanguage language)
    {
        var rawValue = (uint)language;

        plugin.Configuration.DutyVoiceLanguages[duty.ContentFinderConditionId] = rawValue;
        plugin.Configuration.Save();
    }

    private void RemoveVoiceLanguageForDuty(DutyInfo duty)
    {
        if (plugin.Configuration.DutyVoiceLanguages.Remove(duty.ContentFinderConditionId))
        {
            plugin.Configuration.Save();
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

    private void DrawDefaultCutsceneVoiceOption(
        CutsceneVoiceLanguage option,
        CutsceneVoiceLanguage currentDefaultLanguage)
    {
        var isSelected = option == currentDefaultLanguage;
        var label = GetCutsceneVoiceLanguageName(option);

        if(ImGui.Selectable($"{label}##default-{(uint)option}", isSelected))
        {
            var rawValue = (uint)option;

            Plugin.GameConfig.Set(SystemConfigOption.CutsceneMovieVoice, (uint)option);

            plugin.Configuration.DefaultCutsceneVoiceLanguage = rawValue;
            plugin.Configuration.Save();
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
}
