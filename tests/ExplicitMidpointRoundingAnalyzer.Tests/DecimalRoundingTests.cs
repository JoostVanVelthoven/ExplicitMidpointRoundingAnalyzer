using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<
    ExplicitMidpointRoundingAnalyzer,
    ExplicitMidpointRoundingCodeFixProvider>;

public sealed class DecimalRoundingTests
{
    [Theory]
    [InlineData("decimal", "decimal.Round(value)", "decimal.Round(value, MidpointRounding.ToEven)", 0)]
    [InlineData("decimal", "decimal.Round(value)", "decimal.Round(value, MidpointRounding.AwayFromZero)", 1)]
    [InlineData("decimal", "decimal.Round(value, 2)", "decimal.Round(value, 2, MidpointRounding.ToEven)", 0)]
    [InlineData("decimal", "decimal.Round(value, 2)", "decimal.Round(value, 2, MidpointRounding.AwayFromZero)", 1)]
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
            source, Diagnostic().WithLocation(0).WithArguments("Decimal"), fixedSource, actionIndex);
    }

    [Fact]
    public async Task FullyQualifiedDecimalRoundReportsDiagnostic()
    {
        const string test = """
            class C
            {
                decimal M(decimal value)
                {
                    return {|#0:System.Decimal.Round(value, 2)|};
                }
            }
            """;

        await Verify.VerifyAnalyzerAsync(test, Diagnostic().WithLocation(0).WithArguments("Decimal"));
    }

    private static DiagnosticResult Diagnostic()
        => Verify.Diagnostic(ExplicitMidpointRoundingAnalyzer.DiagnosticId);
}
