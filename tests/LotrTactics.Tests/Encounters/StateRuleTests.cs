using LotrTactics.Core.Characters;

namespace LotrTactics.Tests.Encounters;

/// <summary>
/// The five states of design §5 and which changes between them can happen. Every state but killed can be left again:
/// corrupted through specific events, subdued by rescue or escape, gave up by regaining hope. Killed is for good, and so
/// is giving up by leaving for good (sailing West).
/// </summary>
public class StateRuleTests
{
    [Theory]
    [InlineData(CharacterState.Active, CharacterState.Corrupted)]
    [InlineData(CharacterState.Active, CharacterState.Subdued)]
    [InlineData(CharacterState.Active, CharacterState.GaveUp)]
    [InlineData(CharacterState.Active, CharacterState.Killed)]
    [InlineData(CharacterState.Corrupted, CharacterState.Active)]
    [InlineData(CharacterState.Subdued, CharacterState.Active)]
    [InlineData(CharacterState.Subdued, CharacterState.Killed)]
    [InlineData(CharacterState.GaveUp, CharacterState.Active)]
    public void EveryStateButKilledCanBeLeft(CharacterState from, CharacterState to)
    {
        Assert.True(StateRules.CanChange(from, permanent: false, to));
    }

    [Theory]
    [InlineData(CharacterState.Active)]
    [InlineData(CharacterState.Corrupted)]
    [InlineData(CharacterState.Subdued)]
    [InlineData(CharacterState.GaveUp)]
    public void NobodyComesBackFromBeingKilled(CharacterState to)
    {
        Assert.False(StateRules.CanChange(CharacterState.Killed, permanent: true, to));
    }

    [Fact]
    public void GivingUpForGoodCannotBeUndoneThoughDespairCan()
    {
        Assert.True(StateRules.CanChange(CharacterState.GaveUp, permanent: false, CharacterState.Active));
        Assert.False(StateRules.CanChange(CharacterState.GaveUp, permanent: true, CharacterState.Active));
    }

    [Fact]
    public void OnlyGivingUpAndBeingKilledCanBePermanentAndBeingKilledAlwaysIs()
    {
        Assert.Equal(
            [CharacterState.GaveUp, CharacterState.Killed],
            Enum.GetValues<CharacterState>().Where(StateRules.CanBePermanent));
        Assert.Equal([CharacterState.Killed], Enum.GetValues<CharacterState>().Where(StateRules.IsAlwaysPermanent));
    }

    [Theory]
    [InlineData(CharacterState.Active)]
    [InlineData(CharacterState.Subdued)]
    public void ACharacterCannotChangeToTheStateTheyAreIn(CharacterState state)
    {
        Assert.False(StateRules.CanChange(state, permanent: false, state));
    }

    /// <summary>A corrupted character has switched side, and acts for the side they switched to (design §5).</summary>
    [Fact]
    public void OnlyActiveAndCorruptedCharactersAct()
    {
        Assert.Equal([CharacterState.Active, CharacterState.Corrupted], Enum.GetValues<CharacterState>().Where(StateRules.Acts));
    }
}
