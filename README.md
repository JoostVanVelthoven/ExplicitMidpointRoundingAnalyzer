# Explicit Midpoint Rounding Analyzer

Roslyn analyzer that reports calls to `System.Math.Round`, `System.MathF.Round`,
`System.Decimal.Round`, `System.Half.Round`, `System.Double.Round`, and
`System.Single.Round`, .NET 11's `System.Numerics.BFloat16.Round`,
`System.Numerics.Decimal32.Round`, `System.Numerics.Decimal64.Round`,
`System.Numerics.Decimal128.Round`, and generic `System.Numerics.IFloatingPoint<TSelf>.Round`
when the overload omits an explicit `MidpointRounding` argument.

**`Math.Round(2.5)` returns `2`, even though many people expect `3`.**
That implicit choice is easy for both developers and AI coding assistants to miss
when writing or reviewing code. This analyzer requires an explicit
`MidpointRounding` argument so the rounding policy is visible.

## Problem scope

In .NET,
[`Math.Round` defaults to `MidpointRounding.ToEven`](https://learn.microsoft.com/en-us/dotnet/api/system.math.round):
values exactly halfway between two results go to the nearest even result,
also known as banker's rounding.

```csharp
Math.Round(2.5); // 2, not 3
Math.Round(3.5); // 4
Math.Round(4.5); // 4, not 5
```

SQL Server uses a different default:
[`ROUND` rounds midpoint values away from zero](https://learn.microsoft.com/en-us/sql/t-sql/functions/round-transact-sql).

```sql
SELECT ROUND(2.5, 0);  -- 3
SELECT ROUND(-2.5, 0); -- -3
```

Moving the same calculation between SQL Server and .NET can therefore change
the result unless the rounding policy is explicit. A call such as
`Math.Round(value, 2)` specifies the number of decimal places, but still leaves
the midpoint rule implicit.

If the intended policy is "round halves away from zero", as in SQL Server,
the code should say so:

```csharp
var invoiceLineTotal = Math.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
```

Both `ToEven` and `AwayFromZero` are valid policies. The analyzer flags an omitted
rounding mode; it does not decide which policy your application needs or validate
the calculation itself.

## Rule

`EMRA001` reports a warning for calls such as:

```csharp
Math.Round(value);
Math.Round(value, 2);
MathF.Round(floatValue);
decimal.Round(decimalValue);
Half.Round(halfValue);
double.Round(doubleValue);
float.Round(floatValue);
BFloat16.Round(bfloatValue);
Decimal32.Round(decimal32Value);
Decimal64.Round(decimal64Value);
Decimal128.Round(decimal128Value);
T.Round(genericValue);
System.Math.Round(value, 2);
```


![Example image](example.png)

Calls that already specify a rounding mode are ignored:

```csharp
Math.Round(value, MidpointRounding.ToEven);
Math.Round(value, 2, MidpointRounding.AwayFromZero);
Half.Round(halfValue, MidpointRounding.ToEven);
double.Round(value, MidpointRounding.ToEven);
float.Round(floatValue, MidpointRounding.AwayFromZero);
T.Round(genericValue, MidpointRounding.ToEven);
```

## Code fix

The code fix offers both explicit rounding modes:

```csharp
Math.Round(value);
// option 1
Math.Round(value, MidpointRounding.ToEven);

// option 2
Math.Round(value, MidpointRounding.AwayFromZero);
```

## Build 

Building and running the tests requires the .NET 11 SDK. The analyzer and code fix
target .NET Standard 2.0 for compatibility with supported Roslyn hosts.

To create the NuGet package locally:

```bash
dotnet pack src/ExplicitMidpointRoundingAnalyzer/ExplicitMidpointRoundingAnalyzer.csproj -c Release -o artifacts
```

The package version is `2.0.0` by default. CI builds automatically append the
GitHub Actions `GITHUB_RUN_NUMBER` or Azure Pipelines `BUILD_BUILDID` as the
patch version (for example, `2.0.123`). You can still override the version
explicitly with `-p:PackageVersion=2.0.123`.
