using AutoCutsceneVoice.Windows;
using Dalamud.Game.Command;
using Dalamud.Game.Config;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace AutoCutsceneVoice;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IGameConfig GameConfig { get; private set; } = null!;

    private const string CommandName = "/autocsvoice";

    private readonly WindowSystem windowSystem = new("AutoCutsceneVoice");
    private readonly SettingsWindow settingsWindow;
    private readonly MainWindow mainWindow;
    private readonly DutyVoiceLanguageManager dutyVoiceLanguageManager;

    public Plugin()
    {
        var configuration = PluginInterface.GetPluginConfig() as Configuration ?? FirstConfiguration();
        configuration.DutyVoiceLanguages ??= new Dictionary<uint, uint>();
        Theme.Current = ThemePresets.Get(configuration.ThemeName);

        var dutyCatalog = new DutyCatalog();
        dutyVoiceLanguageManager = new DutyVoiceLanguageManager(configuration, dutyCatalog);

        settingsWindow = new SettingsWindow(configuration);
        mainWindow = new MainWindow(configuration, dutyCatalog, dutyVoiceLanguageManager.SettingsApplied, ToggleSettings);
        windowSystem.AddWindow(settingsWindow);
        windowSystem.AddWindow(mainWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo((_, _) => ToggleMain())
        {
            HelpMessage = "Open AutoCutsceneVoice.",
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        // El engranaje y el botón de abrir de /xlplugins.
        PluginInterface.UiBuilder.OpenConfigUi += ToggleSettings;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMain;
    }

    // Recién instalado: el idioma por defecto es el que el jugador ya tiene en el juego.
    private static Configuration FirstConfiguration()
    {
        var configuration = new Configuration { ThemeName = SharedTheme.Find(PluginInterface.ConfigFile.DirectoryName) };
        if (GameConfig.TryGet(SystemConfigOption.CutsceneMovieVoice, out uint current))
            configuration.DefaultCutsceneVoiceLanguage = current;
        return configuration;
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleSettings;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMain;
        windowSystem.RemoveAllWindows();
        CommandManager.RemoveHandler(CommandName);
        dutyVoiceLanguageManager.Dispose();
    }

    private void ToggleSettings() => settingsWindow.Toggle();
    private void ToggleMain() => mainWindow.Toggle();
}
