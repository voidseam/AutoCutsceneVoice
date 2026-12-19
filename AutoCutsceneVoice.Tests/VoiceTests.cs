namespace AutoCutsceneVoice.Tests;

public class VoiceTests
{
    private const uint Japanese = 0, English = 1, German = 2;

    private static VoiceDraft Draft()
    {
        var draft = new VoiceDraft();
        draft.Load(true, English, new Dictionary<uint, uint> { [10] = Japanese });
        return draft;
    }

    [Fact]
    public void A_new_draft_has_no_changes() => Assert.False(Draft().HasChanges);

    [Fact]
    public void Every_kind_of_change_is_noticed()
    {
        var changes = new Action<VoiceDraft>[]
        {
            d => d.Enabled = false, d => d.DefaultLanguage = German, d => d.SetDuty(10, German),
            d => d.SetDuty(10, null), d => d.SetDuty(20, Japanese),
            d => { d.SetDuty(10, null); d.SetDuty(20, Japanese); },
        };
        foreach (var change in changes)
        {
            var draft = Draft();
            change(draft);
            Assert.True(draft.HasChanges);
            draft.Discard();
            Assert.False(draft.HasChanges);
            Assert.Equal(Japanese, draft.Duties[10]);
        }
    }

    [Fact]
    public void Choosing_the_saved_value_again_is_not_a_change()
    {
        var draft = Draft();
        draft.SetDuty(10, German);
        draft.SetDuty(10, Japanese);
        Assert.False(draft.HasChanges);
    }

    [Fact]
    public void The_draft_never_touches_the_saved_settings()
    {
        var saved = new Dictionary<uint, uint> { [10] = Japanese };
        var draft = new VoiceDraft();
        draft.Load(true, English, saved);
        draft.SetDuty(10, German);
        Assert.Equal(Japanese, saved[10]);
    }

    [Fact]
    public void Enters_and_leaves_a_duty_with_its_own_language()
    {
        Assert.Equal((Japanese, true), VoiceRule.Decide(true, Japanese, false, English));
        Assert.Equal((English, false), VoiceRule.Decide(true, null, true, English));
    }

    [Fact]
    public void Leaves_the_game_alone_in_other_duties() =>
        Assert.Equal((null, false), VoiceRule.Decide(true, null, false, English));

    [Fact]
    public void Turning_it_off_inside_a_duty_goes_back_to_the_default()
    {
        Assert.Equal((English, false), VoiceRule.Decide(false, Japanese, true, English));
        Assert.Equal((null, false), VoiceRule.Decide(false, Japanese, false, English));
    }
}
