using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<
    ExplicitMidpointRoundingAnalyzer,
    ExplicitMidpointRoundingCodeFixProvider>;

public sealed class HalfRoundingTests
{
    [Theory]
    [InlineData("Half", "Half.Round(value)", "Half.Round(value, MidpointRounding.ToEven)", 0)]
    [InlineData("Half", "Half.Round(value, 2)", "Half.Round(value, 2, MidpointRounding.AwayFromZero)", 1)]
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
            source, Diagnostic().WithLocation(0).WithArguments("Half"), fixedSource, actionIndex);
    }

    private static DiagnosticResult Diagnostic()
        => Verify.Diagnostic(ExplicitMidpointRoundingAnalyzer.DiagnosticId);
}
