using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<
    ExplicitMidpointRoundingAnalyzer,
    ExplicitMidpointRoundingCodeFixProvider>;

public sealed class GenericFloatingPointRoundingTests
{
    [Theory]
    [InlineData("T", "T.Round(value)", "T.Round(value, MidpointRounding.ToEven)", 0)]
    [InlineData("T", "T.Round(value, 2)", "T.Round(value, 2, MidpointRounding.AwayFromZero)", 1)]
    public async Task RoundReportsDiagnosticAndProducesExpectedCodeFix(
        string valueType, string invocation, string fixedInvocation, int actionIndex)
    {
        var source = $$"""
            using System;
            using System.Numerics;

            class C
            {
                {{valueType}} M<T>({{valueType}} value) where T : IFloatingPoint<T>
                {
                    return {|#0:{{invocation}}|};
                }
            }
            """;
        var fixedSource = $$"""
            using System;
            using System.Numerics;

            class C
            {
                {{valueType}} M<T>({{valueType}} value) where T : IFloatingPoint<T>
                {
                    return {{fixedInvocation}};
                }
            }
            """;

        await Verify.VerifyCodeFixAsync(
            source, Diagnostic().WithLocation(0).WithArguments("IFloatingPoint"), fixedSource, actionIndex);
    }

    [Fact]
    public async Task GenericFloatingPointExplicitMidpointRoundingReportsNoDiagnostic()
    {
        const string test = """
            using System;
            using System.Numerics;

            class C
            {
                T M<T>(T value) where T : IFloatingPoint<T>
                {
                    var toEven = T.Round(value, MidpointRounding.ToEven);
                    var awayFromZero = T.Round(value, 2, MidpointRounding.AwayFromZero);
                    return toEven + awayFromZero;
                }
            }
            """;

        await Verify.VerifyAnalyzerAsync(test);
    }

    private static DiagnosticResult Diagnostic()
        => Verify.Diagnostic(ExplicitMidpointRoundingAnalyzer.DiagnosticId);
}
