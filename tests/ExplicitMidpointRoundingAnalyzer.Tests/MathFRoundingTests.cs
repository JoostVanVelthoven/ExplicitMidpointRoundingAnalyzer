using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<
    ExplicitMidpointRoundingAnalyzer,
    ExplicitMidpointRoundingCodeFixProvider>;

public sealed class MathFRoundingTests
{
    [Theory]
    [InlineData("float", "MathF.Round(value)", "MathF.Round(value, MidpointRounding.ToEven)", 0)]
    [InlineData("float", "MathF.Round(value)", "MathF.Round(value, MidpointRounding.AwayFromZero)", 1)]
    [InlineData("float", "MathF.Round(value, 2)", "MathF.Round(value, 2, MidpointRounding.ToEven)", 0)]
    [InlineData("float", "MathF.Round(value, 2)", "MathF.Round(value, 2, MidpointRounding.AwayFromZero)", 1)]
    public async Task RoundReportsDiagnosticAndProducesExpectedCodeFix(
        string valueType, string invocation, string fixedInvocation, int actionIndex)
    {
        var source = $$"""
            using System;

            class C
            {
                {{valueType}} M({{valueType}} value)
                {
                    return {|#0:{{invocation}}|};
                }
            }
            """;
        var fixedSource = $$"""
            using System;

            class C
            {
                {{valueType}} M({{valueType}} value)
                {
                    return {{fixedInvocation}};
                }
            }
            """;

        await Verify.VerifyCodeFixAsync(
            source, Diagnostic().WithLocation(0).WithArguments("MathF"), fixedSource, actionIndex);
    }

    private static DiagnosticResult Diagnostic()
        => Verify.Diagnostic(ExplicitMidpointRoundingAnalyzer.DiagnosticId);
}
