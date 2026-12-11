using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace ExplicitMidpointRoundingAnalyzer.Tests;

using Verify = CSharpCodeFixVerifier<
    ExplicitMidpointRoundingAnalyzer,
    ExplicitMidpointRoundingCodeFixProvider>;

public sealed class DotNet11RoundingTests
{
    public static IEnumerable<object[]> ImplicitRoundingCases()
    {
        foreach (var typeName in new[] { "BFloat16", "Decimal32", "Decimal64", "Decimal128" })
        foreach (var withDigits in new[] { false, true })
        foreach (var namedArguments in new[] { false, true })
        foreach (var actionIndex in new[] { 0, 1 })
        {
            yield return new object[] { typeName, withDigits, namedArguments, actionIndex };
        }
    }

    [Theory]
    [MemberData(nameof(ImplicitRoundingCases))]
    public async Task ImplicitRoundingReportsDiagnosticAndOffersCompilableFix(
        string typeName, bool withDigits, bool namedArguments, int actionIndex)
    {
        var arguments = (withDigits, namedArguments) switch
        {
            (true, true) => "digits: 2, x: value",
            (true, false) => "value, 2",
            (false, true) => "x: value",
            _ => "value",
        };
        var invocation = $"{typeName}.Round({arguments})";
        var source = $$"""
            using System;
            using System.Numerics;

            class C
            {
                {{typeName}} M({{typeName}} value) => {|#0:{{invocation}}|};
            }
            """;
        var roundingMode = actionIndex == 0 ? "ToEven" : "AwayFromZero";
        var modeArgument = (namedArguments ? "mode: " : "") + $"MidpointRounding.{roundingMode}";
        var fixedInvocation = $"{typeName}.Round({arguments}, {modeArgument})";
        var fixedSource = source.Replace("{|#0:" + invocation + "|}", fixedInvocation);

        await Verify.VerifyCodeFixAsync(
            source,
            Verify.Diagnostic().WithLocation(0).WithArguments(typeName),
            fixedSource,
            actionIndex);
    }

    [Theory]
    [InlineData("BFloat16")]
    [InlineData("Decimal32")]
    [InlineData("Decimal64")]
    [InlineData("Decimal128")]
    public async Task ExplicitRoundingReportsNoDiagnostic(string typeName)
    {
        var source = $$"""
            using System;
            using System.Numerics;

            class C
            {
                void M({{typeName}} value)
                {
                    _ = {{typeName}}.Round(value, MidpointRounding.ToEven);
                    _ = {{typeName}}.Round(value, MidpointRounding.AwayFromZero);
                    _ = {{typeName}}.Round(value, 2, MidpointRounding.ToEven);
                    _ = {{typeName}}.Round(value, 2, MidpointRounding.AwayFromZero);
                }
            }
            """;

        await Verify.VerifyAnalyzerAsync(source);
    }

    [Theory]
    [InlineData("BFloat16")]
    [InlineData("Decimal32")]
    [InlineData("Decimal64")]
    [InlineData("Decimal128")]
    public async Task FullyQualifiedRoundReportsDiagnostic(string typeName)
    {
        var source = $$"""
            class C
            {
                System.Numerics.{{typeName}} M(System.Numerics.{{typeName}} value)
                    => {|#0:System.Numerics.{{typeName}}.Round(value)|};
            }
            """;

        await Verify.VerifyAnalyzerAsync(source, Verify.Diagnostic().WithLocation(0).WithArguments(typeName));
    }
}
