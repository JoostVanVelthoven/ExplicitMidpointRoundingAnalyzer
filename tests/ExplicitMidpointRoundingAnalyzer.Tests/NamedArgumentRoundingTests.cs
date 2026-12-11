using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<
    ExplicitMidpointRoundingAnalyzer,
    ExplicitMidpointRoundingCodeFixProvider>;

public sealed class NamedArgumentRoundingTests
{
    [Theory]
    [InlineData("Math", "double", "Math.Round(digits: 2, value: value)", 0, "ToEven")]
    [InlineData("Math", "double", "Math.Round(digits: 2, value: value)", 1, "AwayFromZero")]
    [InlineData("MathF", "float", "MathF.Round(digits: 2, x: value)", 0, "ToEven")]
    [InlineData("Decimal", "decimal", "decimal.Round(decimals: 2, d: value)", 1, "AwayFromZero")]
    [InlineData("IFloatingPoint", "T", "T.Round(digits: 2, x: value)", 0, "ToEven")]
    public async Task ReorderedNamedArgumentsProduceCompilableCodeFix(
        string diagnosticType, string valueType, string invocation, int actionIndex, string roundingMode)
    {
        var typeParameters = valueType == "T" ? "<T>" : "";
        var constraint = valueType == "T" ? " where T : System.Numerics.IFloatingPoint<T>" : "";
        var source = $$"""
            using System;
            class C
            {
                {{valueType}} M{{typeParameters}}({{valueType}} value){{constraint}}
                    => {|#0:{{invocation}}|};
            }
            """;
        var fixedInvocation = invocation[..^1] + $", mode: MidpointRounding.{roundingMode})";
        var fixedSource = source.Replace("{|#0:" + invocation + "|}", fixedInvocation);

        await Verify.VerifyCodeFixAsync(source, Diagnostic().WithLocation(0).WithArguments(diagnosticType), fixedSource, actionIndex);
    }

    private static DiagnosticResult Diagnostic()
        => Verify.Diagnostic(ExplicitMidpointRoundingAnalyzer.DiagnosticId);
}
