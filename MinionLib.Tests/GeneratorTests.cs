using Xunit;

namespace MinionLib.Tests;

public class GeneratorTests
{
    private const string Usings = """
        using MegaCrit.Sts2.Core.Localization.DynamicVars;
        using MegaCrit.Sts2.Core.ValueProps;
        using MinionLib.Component;
        using MinionLib.Component.Core;
        """;

    /// <summary>
    ///     与示例模组 DamageBlockComponent 相同的写法：生成代码应能针对当前 MinionLib 与游戏 API 编译通过。
    ///     游戏或 MinionLib 的 API 变动导致生成代码失效时，这个测试会先失败。
    /// </summary>
    [Fact]
    public void TypicalComponent_GeneratedCodeCompiles()
    {
        var result = GeneratorTestHelper.Run(Usings + """

            namespace ConsumerMod;

            public sealed partial class DamageBlockComponent : CardComponent
            {
                [ComponentState<DamageVar>(ValueProp.Move)]
                public partial int Damage { get; set; }

                [ComponentState<BlockVar>(ValueProp.Move)]
                public partial int Block { get; set; }

                [ComponentState]
                public partial string? Note { get; set; }
            }
            """);

        Assert.True(result.GeneratorDiagnostics.IsEmpty && result.CompilationErrors.IsEmpty, result.Describe());
        Assert.NotEmpty(result.GeneratedSources);
    }

    [Fact]
    public void NonPartialComponent_ReportsMustBePartial()
    {
        var result = GeneratorTestHelper.Run(Usings + """

            public sealed class Foo : CardComponent
            {
                [ComponentState<DamageVar>(ValueProp.Move)]
                public int Damage { get; set; }
            }
            """);

        Assert.Contains("MLSG206", result.GeneratorDiagnosticIds); // 组件注册
        Assert.Contains("MLSG200", result.GeneratorDiagnosticIds); // ComponentState 动态变量绑定
    }

    [Fact]
    public void ComponentNeitherSealedNorAbstract_ReportsMLSG202()
    {
        var result = GeneratorTestHelper.Run(Usings + """

            public partial class Foo : CardComponent
            {
                [ComponentState]
                public partial int Amount { get; set; }
            }
            """);

        Assert.Contains("MLSG202", result.GeneratorDiagnosticIds);
    }

    [Fact]
    public void InstanceComponentDelegate_ReportsMLSG204()
    {
        var result = GeneratorTestHelper.Run(Usings + """

            public static partial class Delegates
            {
                [ComponentDelegate]
                public static int Twice(int x) => x * 2;
            }

            public partial class Bad
            {
                [ComponentDelegate]
                public int NotStatic(int x) => x;
            }
            """);

        Assert.Contains("MLSG204", result.GeneratorDiagnosticIds);
        Assert.DoesNotContain(result.GeneratorDiagnostics,
            d => d.Id == "MLSG204" && d.GetMessage().Contains("Twice"));
    }
}
