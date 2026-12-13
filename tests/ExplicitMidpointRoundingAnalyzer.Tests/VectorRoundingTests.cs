using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<ExplicitMidpointRoundingAnalyzer, ExplicitMidpointRoundingCodeFixProvider>;

public sealed class VectorRoundingTests
{
    public static IEnumerable<object[]> RoundCases()
    {
        foreach (var owner in new[] { "Vector", "Vector2", "Vector3", "Vector4", "Vector64", "Vector128", "Vector256", "Vector512" })
        foreach (var scalar in owner is "Vector2" or "Vector3" or "Vector4" ? new[] { "float" } : new[] { "float", "double" })
        foreach (var actionIndex in new[] { 0, 1 })
        {
            var valueType = owner is "Vector2" or "Vector3" or "Vector4" ? owner : $"{owner}<{scalar}>";
            yield return new object[] { owner, valueType, actionIndex };
        }
    }

    [Theory]
    [MemberData(nameof(RoundCases))]
    public async Task RoundReportsDiagnosticAndOffersBothFixes(string owner, string valueType, int actionIndex)
    {
        var source = $$"""
            using System;
            using System.Numerics;
            using System.Runtime.Intrinsics;

            class C
            {
                {{valueType}} M({{valueType}} value) => {|#0:{{owner}}.Round(value)|};
            }
            """;
        var mode = actionIndex == 0 ? "ToEven" : "AwayFromZero";
        var fixedSource = source.Replace("{|#0:" + owner + ".Round(value)|}", $"{owner}.Round(value, MidpointRounding.{mode})");
        await Verify.VerifyCodeFixAsync(source, Verify.Diagnostic().WithLocation(0).WithArguments(owner), fixedSource, actionIndex);
    }

    [Theory]
    [MemberData(nameof(RoundCases))]
    public async Task ExplicitRoundingReportsNoDiagnostic(string owner, string valueType, int actionIndex)
    {
        var mode = actionIndex == 0 ? "ToEven" : "AwayFromZero";
        var source = $$"""
            using System;
            using System.Numerics;
            using System.Runtime.Intrinsics;

            class C
            {
                {{valueType}} M({{valueType}} value) => {{owner}}.Round(value, MidpointRounding.{{mode}});
            }
            """;
        await Verify.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task FullyQualifiedRoundWithoutSystemUsingOffersCompilableFix()
    {
        const string source = """
            class C
            {
                System.Numerics.Vector2 M(System.Numerics.Vector2 value)
                    => {|#0:System.Numerics.Vector2.Round(value)|};
            }
            """;
        var fixedSource = source.Replace("{|#0:System.Numerics.Vector2.Round(value)|}",
            "System.Numerics.Vector2.Round(value, System.MidpointRounding.ToEven)");
        await Verify.VerifyCodeFixAsync(source, Verify.Diagnostic().WithLocation(0).WithArguments("Vector2"), fixedSource, 0);
    }

    [Fact]
    public async Task UnrelatedVectorRoundReportsNoDiagnostic()
    {
        const string source = """
            class Vector2
            {
                public static Vector2 Round(Vector2 value) => value;
                Vector2 M(Vector2 value) => Vector2.Round(value);
            }
            """;
        await Verify.VerifyAnalyzerAsync(source);
    }
}
