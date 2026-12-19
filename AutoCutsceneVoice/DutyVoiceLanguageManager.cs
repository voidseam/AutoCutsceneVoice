using Dalamud.Game.Config;

namespace AutoCutsceneVoice;

// Cambia el idioma de las voces al entrar en una duty con idioma propio y lo devuelve al salir.
internal sealed class DutyVoiceLanguageManager : IDisposable
{
    private readonly Configuration configuration;
    private readonly DutyCatalog dutyCatalog;

    // El idioma del juego está cambiado por una duty: falta devolverlo.
    private bool active;

    public DutyVoiceLanguageManager(Configuration configuration, DutyCatalog dutyCatalog)
    {
        this.configuration = configuration;
        this.dutyCatalog = dutyCatalog;

        Plugin.ClientState.TerritoryChanged += OnTerritoryChanged;
        Evaluate(Plugin.ClientState.TerritoryType);
    }

    public void Dispose()
    {
        Plugin.ClientState.TerritoryChanged -= OnTerritoryChanged;
        if (active) ApplyVoiceLanguage(configuration.DefaultCutsceneVoiceLanguage);
        active = false;
    }

    // Se pulsó Apply: lo nuevo cuenta ya, también dentro de una duty.
    public void SettingsApplied(bool defaultChanged)
    {
        Evaluate(Plugin.ClientState.TerritoryType);

        // Fuera de una duty con idioma propio, el idioma por defecto nuevo se pone en el momento.
        if (defaultChanged && !active && configuration.AutoChangeCutsceneVoiceLanguage)
            ApplyVoiceLanguage(configuration.DefaultCutsceneVoiceLanguage);
    }

    private void OnTerritoryChanged(uint territoryTypeId) => Evaluate(territoryTypeId);

    private void Evaluate(uint territoryTypeId)
    {
        uint? dutyLanguage = dutyCatalog.FindByTerritoryTypeId(territoryTypeId) is { } duty
            && configuration.DutyVoiceLanguages.TryGetValue(duty.ContentFinderConditionId, out var language)
                ? language
                : null;

        (var apply, active) = VoiceRule.Decide(
            configuration.AutoChangeCutsceneVoiceLanguage, dutyLanguage, active, configuration.DefaultCutsceneVoiceLanguage);
        if (apply is { } value) ApplyVoiceLanguage(value);
    }

    private static void ApplyVoiceLanguage(uint language) =>
        Plugin.GameConfig.Set(SystemConfigOption.CutsceneMovieVoice, language);
}
