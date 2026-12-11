using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<
    ExplicitMidpointRoundingAnalyzer,
    ExplicitMidpointRoundingCodeFixProvider>;

public sealed class MathRoundingTests
{
    [Theory]
    [InlineData("double", "Math.Round(value)", "Math.Round(value, MidpointRounding.ToEven)", 0)]
    [InlineData("double", "Math.Round(value)", "Math.Round(value, MidpointRounding.AwayFromZero)", 1)]
    [InlineData("double", "Math.Round(value, 2)", "Math.Round(value, 2, MidpointRounding.ToEven)", 0)]
    [InlineData("double", "Math.Round(value, 2)", "Math.Round(value, 2, MidpointRounding.AwayFromZero)", 1)]
    [InlineData("decimal", "Math.Round(value)", "Math.Round(value, MidpointRounding.ToEven)", 0)]
    [InlineData("decimal", "Math.Round(value)", "Math.Round(value, MidpointRounding.AwayFromZero)", 1)]
    [InlineData("decimal", "Math.Round(value, 2)", "Math.Round(value, 2, MidpointRounding.ToEven)", 0)]
    [InlineData("decimal", "Math.Round(value, 2)", "Math.Round(value, 2, MidpointRounding.AwayFromZero)", 1)]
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
            source, Diagnostic().WithLocation(0).WithArguments("Math"), fixedSource, actionIndex);
    }

    [Fact]
    public async Task FullyQualifiedMathRoundReportsDiagnostic()
    {
        const string test = """
            class C
            {
                double M(double value)
                {
                    return {|#0:System.Math.Round(value, 2)|};
                }
            }
            """;

        await Verify.VerifyAnalyzerAsync(test, Diagnostic().WithLocation(0).WithArguments("Math"));
    }

    private static DiagnosticResult Diagnostic()
        => Verify.Diagnostic(ExplicitMidpointRoundingAnalyzer.DiagnosticId);
}
