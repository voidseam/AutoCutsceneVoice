using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Config;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace AutoCutsceneVoice.Windows;

// Ventana principal: idioma por defecto arriba, duties a la izquierda y el idioma de la elegida a la derecha.
// Nada se guarda ni cambia en el juego hasta pulsar Apply.
public sealed class MainWindow : Window
{
    private readonly Configuration configuration;
    private readonly IReadOnlyList<DutyInfo> duties;
    private readonly Action<bool> settingsApplied; // true = cambió el idioma por defecto
    private readonly Action openSettings;
    private readonly VoiceDraft draft = new();

    private DutyInfo? selected;
    private string search = "";
    private bool onlyCustom;
    private (int Colors, int Vars) themePushed;

    public MainWindow(Configuration configuration, DutyCatalog dutyCatalog, Action<bool> settingsApplied, Action openSettings)
        : base("AutoCutsceneVoice###AutoCutsceneVoiceMain", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        this.configuration = configuration;
        this.settingsApplied = settingsApplied;
        this.openSettings = openSettings;
        duties = dutyCatalog.Duties;
        selected = duties.Count > 0 ? duties[0] : null;
        LoadDraft();

        Size = new Vector2(580, 440);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(460, 360), MaximumSize = new Vector2(1400, 1200) };
    }

    public override void PreDraw() => themePushed = Theme.Push();
    public override void PostDraw() => Theme.Pop(themePushed);

    private void LoadDraft() => draft.Load(configuration.AutoChangeCutsceneVoiceLanguage,
        configuration.DefaultCutsceneVoiceLanguage, configuration.DutyVoiceLanguages);

    public override void Draw()
    {
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(8, 6) * ImGuiHelpers.GlobalScale);
        using var padding = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(8, 4) * ImGuiHelpers.GlobalScale);

        DrawGeneral();
        ImGui.Separator();

        var height = -(ImGui.GetFrameHeightWithSpacing() + ImGui.GetStyle().ItemSpacing.Y);
        var listWidth = (float)Math.Floor(ImGui.GetContentRegionAvail().X * 0.55f);
        using (var list = ImRaii.Child("##duties", new Vector2(listWidth, height)))
            if (list) DrawDutyList();
        ImGui.SameLine();
        using (var panel = ImRaii.Child("##duty", new Vector2(0, height), true))
            if (panel) DrawDuty();

        DrawFooter();
    }

    // ---------------------------------------------------------------- Arriba

    private void DrawGeneral()
    {
        var enabled = draft.Enabled;
        if (ImGui.Checkbox("Change the voice language automatically", ref enabled)) draft.Enabled = enabled;
        ImGui.SameLine(ImGui.GetContentRegionMax().X - ButtonWidth("Settings"));
        if (ImGui.Button("Settings")) openSettings();

        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted("Default language");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(190 * ImGuiHelpers.GlobalScale);
        using (var combo = ImRaii.Combo("##default", VoiceLanguages.Name(draft.DefaultLanguage)))
            if (combo)
                foreach (var language in VoiceLanguages.All)
                    if (ImGui.Selectable(VoiceLanguages.Name(language), language == draft.DefaultLanguage)) draft.DefaultLanguage = language;

        var now = Plugin.GameConfig.TryGet(SystemConfigOption.CutsceneMovieVoice, out uint current) ? VoiceLanguages.Name(current) : "unknown";
        Soft($"Used everywhere except in the duties you set below. In the game right now: {now}.");
    }

    // ---------------------------------------------------------------- Lista de duties

    private void DrawDutyList()
    {
        ImGui.SetNextItemWidth(-1);
        Theme.Input("##search", "Search trials and raids...", ref search, 128);
        ImGui.Checkbox($"Only with their own language ({draft.Duties.Count})###onlyCustom", ref onlyCustom);

        using var list = ImRaii.Child("##list", Vector2.Zero, true);
        if (!list) return;

        var any = false;
        foreach (var duty in duties)
        {
            var custom = draft.Duties.TryGetValue(duty.ContentFinderConditionId, out var language);
            if (onlyCustom && !custom) continue;
            if (!duty.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            any = true;

            using var id = ImRaii.PushId((int)duty.ContentFinderConditionId);
            // Las que tienen idioma propio se distinguen por el color y el idioma entre corchetes.
            using var color = ImRaii.PushColor(ImGuiCol.Text, Theme.Lilac, custom);
            var label = custom ? $"[{VoiceLanguages.Name(language)}] {duty.Name}" : duty.Name;
            if (ImGui.Selectable($"{label}###duty", duty == selected)) selected = duty;
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(label);
        }
        if (!any) Soft(onlyCustom && draft.Duties.Count == 0 ? "No duty has its own language yet." : "No duties found.");
    }

    // ---------------------------------------------------------------- La duty elegida

    private void DrawDuty()
    {
        if (selected is not { } duty)
        {
            Soft("No trials or raids found.");
            return;
        }

        using (ImRaii.PushColor(ImGuiCol.Text, Theme.Lilac)) Wrapped(duty.Name);
        Soft($"{duty.ContentTypeName}, level {duty.LevelRequired}");
        ImGui.Separator();

        uint? own = draft.Duties.TryGetValue(duty.ContentFinderConditionId, out var language) ? language : null;
        if (ImGui.RadioButton("Use the default", own is null)) draft.SetDuty(duty.ContentFinderConditionId, null);
        foreach (var option in VoiceLanguages.All)
            if (ImGui.RadioButton(VoiceLanguages.Name(option), own == option)) draft.SetDuty(duty.ContentFinderConditionId, option);
    }

    // ---------------------------------------------------------------- Abajo

    private void DrawFooter()
    {
        var changed = draft.HasChanges;
        ImGui.AlignTextToFramePadding();
        using (ImRaii.PushColor(ImGuiCol.Text, changed ? Theme.Warn : Theme.TextSoft))
            ImGui.TextUnformatted(changed ? "Changes not applied yet" : "Everything is applied");

        ImGui.SameLine(ImGui.GetContentRegionMax().X - ButtonWidth("Discard") - ButtonWidth("Apply") - ImGui.GetStyle().ItemSpacing.X);
        using var disabled = ImRaii.Disabled(!changed);
        if (ImGui.Button("Discard")) draft.Discard();
        ImGui.SameLine();
        if (Theme.PrimaryButton("Apply")) Apply();
    }

    // Un solo guardado con todo lo elegido; después se aplica en el juego.
    private void Apply()
    {
        var defaultChanged = draft.DefaultChanged;
        configuration.AutoChangeCutsceneVoiceLanguage = draft.Enabled;
        configuration.DefaultCutsceneVoiceLanguage = draft.DefaultLanguage;
        configuration.DutyVoiceLanguages = new Dictionary<uint, uint>(draft.Duties);
        configuration.Save();
        LoadDraft();
        settingsApplied(defaultChanged);
    }

    // ---------------------------------------------------------------- Piezas

    private static float ButtonWidth(string label) => ImGui.CalcTextSize(label).X + 2 * ImGui.GetStyle().FramePadding.X;

    private static void Soft(string text)
    {
        using var color = ImRaii.PushColor(ImGuiCol.Text, Theme.TextSoft);
        Wrapped(text);
    }

    private static void Wrapped(string text)
    {
        ImGui.PushTextWrapPos(0);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }
}
