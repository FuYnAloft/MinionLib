using MinionLib.Layout;
using MinionLib.Minion;
using Xunit;

namespace MinionLib.Tests;

/// <summary>
///     DefaultMinionLayout.GenerateGridPoints 只做 Vector2 计算，不触及游戏类型，可脱离游戏运行。
/// </summary>
public class LayoutTests
{
    public static TheoryData<MinionPosition> AllPositions =>
        new(Enum.GetValues<MinionPosition>());

    [Theory]
    [MemberData(nameof(AllPositions))]
    public void ZeroOrNegativeCount_ReturnsEmpty(MinionPosition position)
    {
        Assert.Empty(DefaultMinionLayout.GenerateGridPoints(position, 0));
        Assert.Empty(DefaultMinionLayout.GenerateGridPoints(position, -1));
    }

    [Theory]
    [MemberData(nameof(AllPositions))]
    public void PointsAreDistinctAndCountMatches(MinionPosition position)
    {
        for (var count = 1; count <= 12; count++)
        {
            var points = DefaultMinionLayout.GenerateGridPoints(position, count);
            Assert.Equal(count, points.Count);
            Assert.Equal(count, points.Distinct().Count());
        }
    }

    [Theory]
    [InlineData(MinionPosition.Front, 1)]
    [InlineData(MinionPosition.FrontUpper, 1)]
    [InlineData(MinionPosition.Back, -1)]
    [InlineData(MinionPosition.BackUpper, -1)]
    public void FrontAndBack_StayOnTheirSide(MinionPosition position, int sign)
    {
        for (var count = 1; count <= 12; count++)
            Assert.All(DefaultMinionLayout.GenerateGridPoints(position, count),
                p => Assert.True(p.X * sign >= 0, $"count={count}, point={p}"));
    }

    [Fact]
    public void Upper_IsHorizontallySymmetricAndStacksUpward()
    {
        for (var count = 1; count <= 12; count++)
        {
            var points = DefaultMinionLayout.GenerateGridPoints(MinionPosition.Upper, count);
            Assert.Equal(0f, points.Sum(p => p.X), 3);
            Assert.All(points, p => Assert.True(p.Y <= 0));
        }
    }

    [Theory]
    [InlineData(MinionPosition.Front)]
    [InlineData(MinionPosition.Back)]
    public void ManyMinions_WidthGrowsSublinearly(MinionPosition position)
    {
        float Width(int n) => DefaultMinionLayout.GenerateGridPoints(position, n).Max(p => MathF.Abs(p.X));

        var previous = 0f;
        for (var count = 1; count <= 30; count++)
        {
            var width = Width(count);
            Assert.True(width >= previous - 1e-4f, $"宽度不应随数量减少：count={count}");
            previous = width;
        }

        // 超过拐点后按对数压缩：30 个随从的横向跨度远小于线性的 (30 + 1) / 2。
        Assert.True(Width(30) < 6f, $"width={Width(30)}");
    }
}
