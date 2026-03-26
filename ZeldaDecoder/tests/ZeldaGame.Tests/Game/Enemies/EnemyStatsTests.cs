using FluentAssertions;
using ZeldaGame.Game.Enemies;

namespace ZeldaGame.Tests.Game.Enemies;

public class EnemyStatsTests
{
    [Theory]
    [InlineData("RedOctorok", 1, 1, 1, EnemyDropGroup.A)]
    [InlineData("BlueOctorok", 2, 1, 2, EnemyDropGroup.B)]
    [InlineData("RedMoblin", 2, 1, 1, EnemyDropGroup.A)]
    [InlineData("BlueMoblin", 3, 1, 2, EnemyDropGroup.B)]
    [InlineData("RedTektite", 1, 1, 2, EnemyDropGroup.A)]
    [InlineData("BlueTektite", 1, 1, 3, EnemyDropGroup.B)]
    [InlineData("RedLeever", 2, 1, 2, EnemyDropGroup.B)]
    [InlineData("BlueLeever", 4, 1, 3, EnemyDropGroup.C)]
    [InlineData("Zora", 2, 1, 1, EnemyDropGroup.C)]
    [InlineData("RedLynel", 4, 2, 2, EnemyDropGroup.C)]
    [InlineData("BlueLynel", 6, 4, 3, EnemyDropGroup.C)]
    [InlineData("Peahat", 2, 1, 2, EnemyDropGroup.B)]
    [InlineData("Armos", 3, 1, 2, EnemyDropGroup.A)]
    [InlineData("Ghini", 5, 1, 1, EnemyDropGroup.X)]
    [InlineData("Stalfos", 2, 1, 2, EnemyDropGroup.D)]
    [InlineData("RedDarknut", 4, 1, 2, EnemyDropGroup.C)]
    [InlineData("BlueDarknut", 8, 2, 2, EnemyDropGroup.B)]
    [InlineData("RedWizzrobe", 3, 1, 2, EnemyDropGroup.C)]
    [InlineData("BlueWizzrobe", 3, 2, 2, EnemyDropGroup.D)]
    [InlineData("Gibdo", 6, 1, 1, EnemyDropGroup.D)]
    [InlineData("LikeLike", 4, 1, 1, EnemyDropGroup.D)]
    [InlineData("Keese", 1, 1, 2, EnemyDropGroup.X)]
    [InlineData("Gel", 1, 1, 1, EnemyDropGroup.X)]
    [InlineData("Zol", 2, 1, 1, EnemyDropGroup.D)]
    [InlineData("Rope", 2, 1, 3, EnemyDropGroup.B)]
    [InlineData("Vire", 4, 1, 2, EnemyDropGroup.C)]
    [InlineData("PolsVoice", 6, 1, 2, EnemyDropGroup.D)]
    [InlineData("Wallmaster", 2, 1, 1, EnemyDropGroup.X)]
    public void GetStats_ReturnsNesAccurateValues(string typeId, int expectedHp, int expectedDamage, int expectedSpeed, EnemyDropGroup expectedGroup)
    {
        var stat = EnemyStats.Get(typeId);

        stat.HP.Should().Be(expectedHp);
        stat.ContactDamage.Should().Be(expectedDamage);
        stat.Speed.Should().Be(expectedSpeed);
        stat.DropGroup.Should().Be(expectedGroup);
    }

    [Fact]
    public void GetStats_UnknownType_ReturnsDefaultStats()
    {
        var stat = EnemyStats.Get("UnknownEnemy");

        stat.HP.Should().Be(1);
        stat.ContactDamage.Should().Be(1);
        stat.Speed.Should().Be(1);
        stat.DropGroup.Should().Be(EnemyDropGroup.X);
    }

    [Fact]
    public void AllStats_ContainsAtLeast28Types()
    {
        EnemyStats.AllTypes.Count.Should().BeGreaterThanOrEqualTo(28);
    }
}
