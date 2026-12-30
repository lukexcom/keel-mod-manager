using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SeaPowerKeel.ModManager.Tests;

public class ProfileChangeTests
{
    private static ModEntry Mod(ulong id, bool on, string folder = null) => new() { SteamId = id, On = on, Folder = "/mods/" + (folder ?? id.ToString()) };

    private static (string, bool, ulong) Line(ulong id, bool on, string dir = null) => (dir ?? id.ToString(), on, id);

    private static ulong[] Ids(IEnumerable<ModEntry> mods) => mods.Select(m => m.SteamId).ToArray();

    [Fact]
    public void Says_what_goes_on_and_off_and_what_the_profile_does_not_know()
    {
        var mods = new List<ModEntry> { Mod(1, true), Mod(2, false), Mod(3, true), Mod(4, true), Mod(5, false) };
        ProfileChange change = ProfileChange.Of(new[] { Line(1, true), Line(2, true), Line(3, false) }, mods);

        Assert.Equal(new ulong[] { 2 }, Ids(change.SwitchOn));
        Assert.Equal(new ulong[] { 3 }, Ids(change.SwitchOff));
        Assert.Equal(new ulong[] { 4 }, Ids(change.Unknown));
        Assert.False(change.OtherOrder);
        Assert.False(change.ChangesNothing);
    }

    [Fact]
    public void Names_only_the_missing_mods_that_were_on()
    {
        ProfileChange change = ProfileChange.Of(new[] { Line(1, true), Line(8, true), Line(9, false), Line(0, true, "Local") }, new List<ModEntry> { Mod(1, true) });

        Assert.Equal(new[] { ("8", 8ul), ("Local", 0ul) }, change.NotInstalled);
    }

    [Fact]
    public void Another_order_of_the_mods_that_are_on_is_a_change()
    {
        var mods = new List<ModEntry> { Mod(1, true), Mod(2, true), Mod(3, false) };

        Assert.True(ProfileChange.Of(new[] { Line(2, true), Line(1, true) }, mods).OtherOrder);
        Assert.True(ProfileChange.Of(new[] { Line(3, false), Line(1, true), Line(2, true) }, mods).ChangesNothing);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void A_local_folder_named_after_a_Workshop_item_is_ambiguous(bool localOn, bool workshopFirst)
    {
        ModEntry workshop = Mod(42, true), local = Mod(0, false, "42");
        var mods = workshopFirst ? new[] { workshop, local } : new[] { local, workshop };
        ProfileChange change = ProfileChange.Of(new[] { Line(42, true), Line(0, localOn, "42") }, mods);

        Assert.Equal("42", change.AmbiguousFolder);
        Assert.False(change.ChangesNothing);
    }

    [Fact]
    public void The_item_id_alone_is_unambiguous_even_if_a_local_folder_has_that_name()
    {
        var mods = new[] { Mod(0, false, "42"), Mod(42, true) };

        Assert.True(ProfileChange.Of(new[] { Line(42, true) }, mods).ChangesNothing);
    }

    [Fact]
    public void A_local_copy_is_found_by_its_folder()
    {
        var mods = new List<ModEntry> { Mod(0, true, "Mine") };

        Assert.True(ProfileChange.Of(new[] { Line(0, true, "Mine") }, mods).ChangesNothing);
        Assert.True(ProfileChange.Of(new[] { Line(7, true, "Mine") }, mods).ChangesNothing);
    }
}
