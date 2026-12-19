namespace AutoCutsceneVoice;

// Lo que el jugador está eligiendo en la ventana, solo en memoria: se guarda cuando pulsa Apply.
// No usa nada de Dalamud, para poder probarlo.
public sealed class VoiceDraft
{
    private readonly Dictionary<uint, uint> duties = [];
    private Dictionary<uint, uint> savedDuties = [];
    private bool savedEnabled;
    private uint savedDefault;

    public bool Enabled { get; set; }
    public uint DefaultLanguage { get; set; }

    // Clave: ContentFinderConditionId de la duty. Solo las que tienen idioma propio.
    public IReadOnlyDictionary<uint, uint> Duties => duties;

    public bool DefaultChanged => DefaultLanguage != savedDefault;

    public bool HasChanges => Enabled != savedEnabled || DefaultChanged
        || duties.Count != savedDuties.Count
        || duties.Any(d => !savedDuties.TryGetValue(d.Key, out var language) || language != d.Value);

    // Toma lo guardado como punto de partida.
    public void Load(bool enabled, uint defaultLanguage, IReadOnlyDictionary<uint, uint> dutyLanguages)
    {
        savedEnabled = enabled;
        savedDefault = defaultLanguage;
        savedDuties = new Dictionary<uint, uint>(dutyLanguages);
        Discard();
    }

    // Vuelve a lo último guardado.
    public void Discard()
    {
        Enabled = savedEnabled;
        DefaultLanguage = savedDefault;
        duties.Clear();
        foreach (var (duty, language) in savedDuties) duties[duty] = language;
    }

    // language null = la duty usa el idioma por defecto.
    public void SetDuty(uint duty, uint? language)
    {
        if (language is { } value) duties[duty] = value;
        else duties.Remove(duty);
    }
}
