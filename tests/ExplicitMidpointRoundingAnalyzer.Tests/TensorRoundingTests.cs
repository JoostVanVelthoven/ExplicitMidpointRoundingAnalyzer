using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<ExplicitMidpointRoundingAnalyzer, ExplicitMidpointRoundingCodeFixProvider>;

public sealed class TensorRoundingTests
{
    public static IEnumerable<object[]> RoundCases()
    {
        foreach (var owner in new[] { "Tensor", "TensorPrimitives" })
        foreach (var withDestination in owner == "Tensor" ? new[] { false, true } : new[] { true })
        foreach (var withDigits in new[] { false, true })
        foreach (var namedArguments in new[] { false, true })
        foreach (var actionIndex in new[] { 0, 1 })
        {
            yield return new object[] { owner, withDestination, withDigits, namedArguments, actionIndex };
        }
    }

    [Theory]
    [MemberData(nameof(RoundCases))]
    public async Task RoundReportsDiagnosticAndProducesCompilableFix(
        string owner, bool withDestination, bool withDigits, bool namedArguments, int actionIndex)
    {
        var arguments = namedArguments
            ? (withDestination ? "destination: destination, " : "") + (withDigits ? "digits: 2, " : "") + "x: source"
            : "source" + (withDigits ? ", 2" : "") + (withDestination ? ", destination" : "");
        var invocation = $"{owner}.Round<double>({arguments})";
        var source = CreateSource(owner, "{|#0:" + invocation + "|}");
        var mode = actionIndex == 0 ? "ToEven" : "AwayFromZero";
        var fixedArguments = namedArguments
            ? arguments + $", mode: MidpointRounding.{mode}"
            : "source" + (withDigits ? ", 2" : "") + $", MidpointRounding.{mode}" + (withDestination ? ", destination" : "");
        var fixedSource = CreateSource(owner, $"{owner}.Round<double>({fixedArguments})");

        await Verify.VerifyCodeFixAsync(source, Verify.Diagnostic().WithLocation(0).WithArguments(owner), fixedSource, actionIndex);
    }

    [Theory]
    [InlineData("Tensor")]
    [InlineData("TensorPrimitives")]
    public async Task NamedSourceAndPositionalDestinationPreserveArgumentBinding(string owner)
    {
        var source = CreateSource(owner, $"{{|#0:{owner}.Round<double>(x: source, destination)|}}");
        var fixedSource = CreateSource(owner, $"{owner}.Round<double>(x: source, destination: destination, mode: MidpointRounding.ToEven)");
        await Verify.VerifyCodeFixAsync(source, Verify.Diagnostic().WithLocation(0).WithArguments(owner), fixedSource, 0);
    }

    [Theory]
    [InlineData("Tensor")]
    [InlineData("TensorPrimitives")]
    public async Task ExplicitRoundingReportsNoDiagnostic(string owner)
    {
        var statements = $"{owner}.Round<double>(source, MidpointRounding.ToEven, destination);\n" +
            $"{owner}.Round<double>(source, 2, MidpointRounding.AwayFromZero, destination)";
        await Verify.VerifyAnalyzerAsync(CreateSource(owner, statements));
    }

    [Fact]
    public async Task ExplicitInArgumentsArePreserved()
    {
        var source = CreateSource("Tensor", "{|#0:Tensor.Round<double>(in source, in destination)|}");
        var fixedSource = CreateSource("Tensor", "Tensor.Round<double>(in source, MidpointRounding.ToEven, in destination)");
        await Verify.VerifyCodeFixAsync(source, Verify.Diagnostic().WithLocation(0).WithArguments("Tensor"), fixedSource, 0);
    }

    [Fact]
    public async Task UnrelatedTensorRoundReportsNoDiagnostic()
    {
        const string source = """
            class Tensor
            {
                public static double Round(double value) => value;
                double M(double value) => Tensor.Round(value);
            }
            """;
        await Verify.VerifyAnalyzerAsync(source);
    }

    private static string CreateSource(string owner, string invocation)
    {
        var sourceType = owner == "Tensor" ? "ReadOnlyTensorSpan<double>" : "ReadOnlySpan<double>";
        var destinationType = owner == "Tensor" ? "TensorSpan<double>" : "Span<double>";
        return $$"""
            using System;
            using System.Numerics.Tensors;

            class C
            {
                void M({{sourceType}} source, {{destinationType}} destination)
                {
                    {{invocation}};
                }
            }
            """;
    }
}
