namespace AutoCutsceneVoice;

// Decide qué idioma poner. Sin nada de Dalamud, para poder probarlo.
public static class VoiceRule
{
    // dutyLanguage: idioma propio de la duty actual (null = no tiene, o no estás en una).
    // active: el plugin ya cambió el idioma por una duty y todavía no lo ha devuelto.
    // Devuelve el idioma a poner (null = no tocar el juego) y si queda un cambio por devolver.
    public static (uint? Apply, bool Active) Decide(bool enabled, uint? dutyLanguage, bool active, uint defaultLanguage)
    {
        if (enabled && dutyLanguage is { } language) return (language, true);
        return active ? (defaultLanguage, false) : (null, false);
    }
}
