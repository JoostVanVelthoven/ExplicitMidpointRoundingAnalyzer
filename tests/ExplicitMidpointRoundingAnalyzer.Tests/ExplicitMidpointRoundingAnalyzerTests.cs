using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<
    ExplicitMidpointRoundingAnalyzer,
    ExplicitMidpointRoundingCodeFixProvider>;

public sealed class ExplicitMidpointRoundingAnalyzerTests
{
    [Fact]
    public async Task ExplicitMidpointRoundingReportsNoDiagnostic()
    {
        const string test = """
            using System;

            class C
            {
                double M(double value)
                {
                    var toEven = Math.Round(value, MidpointRounding.ToEven);
                    var awayFromZero = Math.Round(value, 2, MidpointRounding.AwayFromZero);
                    var decimalToEven = Math.Round((decimal)value, MidpointRounding.ToEven);
                    var decimalAwayFromZero = Math.Round((decimal)value, 2, MidpointRounding.AwayFromZero);
                    var decimalStaticToEven = decimal.Round((decimal)value, MidpointRounding.ToEven);
                    var decimalStaticAwayFromZero = decimal.Round((decimal)value, 2, MidpointRounding.AwayFromZero);
                    var mathFToEven = MathF.Round((float)value, MidpointRounding.ToEven);
                    var mathFAwayFromZero = MathF.Round((float)value, 2, MidpointRounding.AwayFromZero);
                    var halfToEven = Half.Round((Half)value, MidpointRounding.ToEven);
                    var halfAwayFromZero = Half.Round((Half)value, 2, MidpointRounding.AwayFromZero);
                    var doubleToEven = double.Round(value, MidpointRounding.ToEven);
                    var doubleAwayFromZero = double.Round(value, 2, MidpointRounding.AwayFromZero);
                    var singleToEven = float.Round((float)value, MidpointRounding.ToEven);
                    var singleAwayFromZero = float.Round((float)value, 2, MidpointRounding.AwayFromZero);
                    return toEven + awayFromZero + (double)decimalToEven + (double)decimalAwayFromZero + (double)decimalStaticToEven + (double)decimalStaticAwayFromZero + mathFToEven + mathFAwayFromZero + (double)halfToEven + (double)halfAwayFromZero + doubleToEven + doubleAwayFromZero + singleToEven + singleAwayFromZero;
                }
            }
            """;

        await Verify.VerifyAnalyzerAsync(test);
    }

    [Fact]
    public async Task NonSystemRoundReportsNoDiagnostic()
    {
        const string test = """
            class C
            {
                double M(double value)
                {
                    return Math.Round(value);
                }
            }

            static class Math
            {
                public static double Round(double value) => value;
            }
            """;

        await Verify.VerifyAnalyzerAsync(test);
    }

    private static DiagnosticResult Diagnostic()
        => Verify.Diagnostic(ExplicitMidpointRoundingAnalyzer.DiagnosticId);
}
