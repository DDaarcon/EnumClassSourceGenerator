using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EnumClassSourceGenerator.UnitTests.Tests;

public class EnumClassValueAttributeTests
{
    [Fact]
    public void When_ExplicitIndexesAreMixedWithAutomaticIndexes_Then_ShouldContinueFromPreviousValue()
    {
        const string source = """
            using EnumClasses;
            using ValueDefinition = EnumClasses.EnumClassValueAttribute;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class MixedIndexesEnum
            {
                private const int IndexAnchor = 10;

                public static MixedIndexesEnum Zero { get; } = new();

                [ValueDefinition(IndexAnchor + 2)]
                public static MixedIndexesEnum Twelve { get; } = new();

                [EnumClassValue]
                public static readonly MixedIndexesEnum Thirteen = new();

                [global::EnumClasses.EnumClassValue(20)]
                public static MixedIndexesEnum Twenty { get; } = new();

                public static readonly MixedIndexesEnum TwentyOne = new();
            }
            """;

        var (result, outputCompilation) = RunGenerator(source);

        result.Diagnostics.Should().NotContain(x => x.Severity == DiagnosticSeverity.Error);
        GetErrors(outputCompilation).Should().BeEmpty();

        var generatedSource = GetGeneratedSource(result, "Consumer.MixedIndexesEnum.g.cs");
        generatedSource.Should().Contain("Zero.EnumIndex = 0;");
        generatedSource.Should().Contain("Twelve.EnumIndex = 12;");
        generatedSource.Should().Contain("Thirteen.EnumIndex = 13;");
        generatedSource.Should().Contain("Twenty.EnumIndex = 20;");
        generatedSource.Should().Contain("TwentyOne.EnumIndex = 21;");

        generatedSource.Contains("0 => Zero,").Should().BeTrue();
        generatedSource.Contains("12 => Twelve,").Should().BeTrue();
        generatedSource.Contains("13 => Thirteen,").Should().BeTrue();
        generatedSource.Contains("20 => Twenty,").Should().BeTrue();
        generatedSource.Contains("21 => TwentyOne,").Should().BeTrue();
    }

    [Fact]
    public void When_ExplicitIndexIsNegative_Then_ShouldContinueTowardZero()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class NegativeIndexesEnum
            {
                [EnumClassValue(-2)]
                public static NegativeIndexesEnum NegativeTwo { get; } = new();

                public static NegativeIndexesEnum NegativeOne { get; } = new();
            }
            """;

        var (result, outputCompilation) = RunGenerator(source);

        result.Diagnostics.Should().NotContain(x => x.Severity == DiagnosticSeverity.Error);
        GetErrors(outputCompilation).Should().BeEmpty();

        var generatedSource = GetGeneratedSource(result, "Consumer.NegativeIndexesEnum.g.cs");
        generatedSource.Should().Contain("NegativeTwo.EnumIndex = -2;");
        generatedSource.Should().Contain("NegativeOne.EnumIndex = -1;");
        generatedSource.Contains("-2 => NegativeTwo,").Should().BeTrue();
        generatedSource.Contains("-1 => NegativeOne,").Should().BeTrue();
    }

    [Fact]
    public void When_TwoValuesResolveToSameIndex_Then_ShouldReportBothValues()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class DuplicateIndexesEnum
            {
                [EnumClassValue(4)]
                public static DuplicateIndexesEnum First { get; } = new();

                [EnumClassValue(2 + 2)]
                public static DuplicateIndexesEnum Second { get; } = new();
            }
            """;

        var (result, _) = RunGenerator(source);

        var diagnostics = result.Diagnostics.Where(x => x.Id == "ENUMCLGEN012").ToArray();
        diagnostics.Should().HaveCount(2);
        diagnostics.Should().Contain(x => x.GetMessage().Contains("'First'") && x.GetMessage().Contains("'Second'"));
        diagnostics.Should().Contain(x => x.GetMessage().Contains("'Second'") && x.GetMessage().Contains("'First'"));

        var generatedSource = GetGeneratedSource(result, "Consumer.DuplicateIndexesEnum.g.cs");
        generatedSource.Should().NotContain("First.EnumIndex");
        generatedSource.Should().NotContain("Second.EnumIndex");
    }

    [Fact]
    public void When_ExplicitSerializedNamesOverlap_Then_ShouldReportEveryValue()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class DuplicateSerializedNamesEnum
            {
                [EnumClassValue(SerializedName = "duplicate")]
                public static DuplicateSerializedNamesEnum First { get; } = new();

                [EnumClassValue(enumIndex: 2, serializedName: "duplicate")]
                public static readonly DuplicateSerializedNamesEnum Second = new();
            }
            """;

        var (result, _) = RunGenerator(source);

        var diagnostics = result.Diagnostics.Where(x => x.Id == "ENUMCLGEN024").ToArray();
        diagnostics.Should().HaveCount(2);
        diagnostics.Should().OnlyContain(x => x.Severity == DiagnosticSeverity.Error);
        diagnostics.Select(x => x.GetMessage()).Should().BeEquivalentTo(
            "Enum Class 'DuplicateSerializedNamesEnum' value 'First' uses serialized name 'duplicate', which is also used by 'Second'",
            "Enum Class 'DuplicateSerializedNamesEnum' value 'Second' uses serialized name 'duplicate', which is also used by 'First'");

        var generatedSource = GetGeneratedSource(result, "Consumer.DuplicateSerializedNamesEnum.g.cs");
        generatedSource.Should().NotContain("First._serializedName");
        generatedSource.Should().NotContain("Second._serializedName");
    }

    [Fact]
    public void When_ExplicitSerializedNameOverlapsImplicitMemberName_Then_ShouldReportBothValues()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class ExplicitAndImplicitSerializedNamesEnum
            {
                public static ExplicitAndImplicitSerializedNamesEnum DefaultProperty { get; } = new();

                [EnumClassValue(SerializedName = "DefaultProperty")]
                public static readonly ExplicitAndImplicitSerializedNamesEnum ExplicitForProperty = new();

                public static readonly ExplicitAndImplicitSerializedNamesEnum DefaultField = new();

                [EnumClassValue(SerializedName = "DefaultField")]
                public static ExplicitAndImplicitSerializedNamesEnum ExplicitForField { get; } = new();
            }
            """;

        var (result, _) = RunGenerator(source);

        var diagnostics = result.Diagnostics.Where(x => x.Id == "ENUMCLGEN024").ToArray();
        diagnostics.Should().HaveCount(4);
        diagnostics.Select(x => x.GetMessage()).Should().BeEquivalentTo(
            "Enum Class 'ExplicitAndImplicitSerializedNamesEnum' value 'DefaultProperty' uses serialized name 'DefaultProperty', which is also used by 'ExplicitForProperty'",
            "Enum Class 'ExplicitAndImplicitSerializedNamesEnum' value 'ExplicitForProperty' uses serialized name 'DefaultProperty', which is also used by 'DefaultProperty'",
            "Enum Class 'ExplicitAndImplicitSerializedNamesEnum' value 'DefaultField' uses serialized name 'DefaultField', which is also used by 'ExplicitForField'",
            "Enum Class 'ExplicitAndImplicitSerializedNamesEnum' value 'ExplicitForField' uses serialized name 'DefaultField', which is also used by 'DefaultField'");
    }

    [Fact]
    public void When_ExplicitSerializedNameIsSharedByCommaSeparatedFields_Then_ShouldReportEveryField()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class SharedSerializedNameEnum
            {
                [EnumClassValue(SerializedName = "shared")]
                public static readonly SharedSerializedNameEnum First = new(), Second = new();
            }
            """;

        var (result, _) = RunGenerator(source);

        result.Diagnostics.Count(x => x.Id == "ENUMCLGEN024").Should().Be(2);

        var generatedSource = GetGeneratedSource(result, "Consumer.SharedSerializedNameEnum.g.cs");
        generatedSource.Should().NotContain("First._serializedName");
        generatedSource.Should().NotContain("Second._serializedName");
    }

    [Fact]
    public void When_ValueInitializerIsObviouslyNullOrDefault_Then_ShouldReportAndSkipValue()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class NullInitializedEnum
            {
                public static readonly NullInitializedEnum Null = null!;
                public static readonly NullInitializedEnum DefaultLiteral = default!;
                public static NullInitializedEnum DefaultExpression { get; } = default(NullInitializedEnum)!;
                public static readonly NullInitializedEnum Valid = new();
            }
            """;

        var (result, outputCompilation) = RunGenerator(source);

        var diagnostics = result.Diagnostics.Where(x => x.Id == "ENUMCLGEN025").ToArray();
        diagnostics.Should().HaveCount(3);
        diagnostics.Should().OnlyContain(x => x.Severity == DiagnosticSeverity.Error);
        diagnostics.Select(x => x.GetMessage()).Should().BeEquivalentTo(
            "Enum Class value 'Null' on 'NullInitializedEnum' is initialized to null or default",
            "Enum Class value 'DefaultLiteral' on 'NullInitializedEnum' is initialized to null or default",
            "Enum Class value 'DefaultExpression' on 'NullInitializedEnum' is initialized to null or default");

        var generatedSource = GetGeneratedSource(result, "Consumer.NullInitializedEnum.g.cs");
        generatedSource.Should().NotContain("nameof(Null)");
        generatedSource.Should().NotContain("nameof(DefaultLiteral)");
        generatedSource.Should().NotContain("nameof(DefaultExpression)");
        generatedSource.Should().Contain("nameof(Valid)");
        generatedSource.Should().Contain("ValidateDeclaredValues(_allValues);");
        GetErrors(outputCompilation).Should().BeEmpty();
    }

    [Fact]
    public void When_ValueInitializerDirectlyAliasesDeclaredValue_Then_ShouldReportAndSkipAlias()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class AliasedEnum
            {
                public static readonly AliasedEnum One = new();
                public static readonly AliasedEnum FieldAlias = (One!);
                public static AliasedEnum PropertyAlias { get; } = (AliasedEnum)AliasedEnum.One;
            }
            """;

        var (result, outputCompilation) = RunGenerator(source);

        var diagnostics = result.Diagnostics.Where(x => x.Id == "ENUMCLGEN026").ToArray();
        diagnostics.Should().HaveCount(2);
        diagnostics.Should().OnlyContain(x => x.Severity == DiagnosticSeverity.Error);
        diagnostics.Select(x => x.GetMessage()).Should().BeEquivalentTo(
            "Enum Class value 'FieldAlias' on 'AliasedEnum' directly aliases declared value 'One'; each value must be a distinct instance",
            "Enum Class value 'PropertyAlias' on 'AliasedEnum' directly aliases declared value 'One'; each value must be a distinct instance");

        var generatedSource = GetGeneratedSource(result, "Consumer.AliasedEnum.g.cs");
        generatedSource.Should().Contain("nameof(One)");
        generatedSource.Should().NotContain("nameof(FieldAlias)");
        generatedSource.Should().NotContain("nameof(PropertyAlias)");
        generatedSource.Should().Contain("ValidateDeclaredValues(_allValues);");
        generatedSource.Should().Contain("foreach (var value in values)");
        generatedSource.IndexOf("_allValues =", StringComparison.Ordinal).Should().BeLessThan(
            generatedSource.IndexOf("ValidateDeclaredValues(_allValues);", StringComparison.Ordinal));
        generatedSource.IndexOf("ValidateDeclaredValues(_allValues);", StringComparison.Ordinal).Should().BeLessThan(
            generatedSource.IndexOf("One.EnumIndex = 0;", StringComparison.Ordinal));
        GetErrors(outputCompilation).Should().BeEmpty();
    }

    [Fact]
    public void When_ExplicitIndexIsSharedByCommaSeparatedFields_Then_ShouldRequireSeparateDeclarations()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class SharedAttributeEnum
            {
                [EnumClassValue(7)]
                public static readonly SharedAttributeEnum First = new(), Second = new();

                public static readonly SharedAttributeEnum Following = new();
            }
            """;

        var (result, _) = RunGenerator(source);

        var diagnostic = result.Diagnostics.Should()
            .ContainSingle(x => x.Id == "ENUMCLGEN014")
            .Which;
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage().Should().Be(
            "EnumClassValueAttribute with an index cannot be applied to a field declaration containing multiple values; split the values into separate declarations");
        diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan)
            .Should().Be("EnumClassValue(7)");
        result.Diagnostics.Should().NotContain(x => x.Id == "ENUMCLGEN012");

        var generatedSource = GetGeneratedSource(result, "Consumer.SharedAttributeEnum.g.cs");
        generatedSource.Should().NotContain("First.EnumIndex");
        generatedSource.Should().NotContain("Second.EnumIndex");
        generatedSource.Should().Contain("Following.EnumIndex = 8;");
    }

    [Fact]
    public void When_ParameterlessAttributeIsSharedByCommaSeparatedFields_Then_ShouldAllowAutomaticIndexes()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class SharedMarkerAttributeEnum
            {
                [EnumClassValue]
                public static readonly SharedMarkerAttributeEnum First = new(), Second = new();
            }
            """;

        var (result, outputCompilation) = RunGenerator(source);

        result.Diagnostics.Should().NotContain(x => x.Id == "ENUMCLGEN014");
        GetErrors(outputCompilation).Should().BeEmpty();

        var generatedSource = GetGeneratedSource(result, "Consumer.SharedMarkerAttributeEnum.g.cs");
        generatedSource.Should().Contain("First.EnumIndex = 0;");
        generatedSource.Should().Contain("Second.EnumIndex = 1;");
    }

    [Fact]
    public void When_AutomaticIndexWouldExceedIntMaxValue_Then_ShouldReportCollision()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class MaximumIndexEnum
            {
                [EnumClassValue(int.MaxValue)]
                public static MaximumIndexEnum Maximum { get; } = new();

                public static MaximumIndexEnum Following { get; } = new();
            }
            """;

        var (result, _) = RunGenerator(source);

        result.Diagnostics.Count(x => x.Id == "ENUMCLGEN012").Should().Be(2);

        var generatedSource = GetGeneratedSource(result, "Consumer.MaximumIndexEnum.g.cs");
        generatedSource.Should().NotContain("Maximum.EnumIndex");
        generatedSource.Should().NotContain("Following.EnumIndex");
    }

    [Fact]
    public void When_ExplicitAttributeIndexesAreUsedWithRuntimeAssignment_Then_ShouldReportWarningForEachAttribute()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(
                GenerateJsonConverter = false,
                IndexAssignmentMode = IndexAssignmentMode.RuntimeAtValueInit)]
            internal partial class RuntimeIndexedEnum
            {
                [EnumClassValue(100)]
                public static RuntimeIndexedEnum First { get; } = new() { EnumIndex = 10 };

                [global::EnumClasses.EnumClassValue(200)]
                public static readonly RuntimeIndexedEnum Second = new() { EnumIndex = 20 };
            }
            """;

        var (result, outputCompilation) = RunGenerator(source);

        var diagnostics = result.Diagnostics
            .Where(x => x.Id == "ENUMCLGEN013")
            .ToArray();

        diagnostics.Should().HaveCount(2);
        diagnostics.Should().OnlyContain(x =>
            x.Severity == DiagnosticSeverity.Warning
            && x.GetMessage() == "Index specified in EnumClassValueAttribute is ignored when IndexAssignmentMode uses runtime assignment");
        diagnostics.Select(x => x.Location.SourceTree!.GetText().ToString(x.Location.SourceSpan))
            .Should().BeEquivalentTo(
                "EnumClassValue(100)",
                "global::EnumClasses.EnumClassValue(200)");

        GetErrors(outputCompilation).Should().BeEmpty();

        var generatedSource = GetGeneratedSource(result, "Consumer.RuntimeIndexedEnum.g.cs");
        generatedSource.Should().Contain("public required int EnumIndex");
        generatedSource.Should().NotContain("First.EnumIndex = 100;");
        generatedSource.Should().NotContain("Second.EnumIndex = 200;");
    }

    [Fact]
    public void When_AttributeDoesNotProvideRedundantRuntimeIndex_Then_ShouldNotReportWarning()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(
                GenerateJsonConverter = false,
                IndexAssignmentMode = IndexAssignmentMode.RuntimeAtValueInit)]
            internal partial class RuntimeIndexedEnum
            {
                [EnumClassValue]
                public static RuntimeIndexedEnum First { get; } = new() { EnumIndex = 10 };
            }

            [EnumClass(GenerateJsonConverter = false)]
            internal partial class CompileTimeIndexedEnum
            {
                [EnumClassValue(100)]
                public static CompileTimeIndexedEnum First { get; } = new();
            }
            """;

        var (result, outputCompilation) = RunGenerator(source);

        result.Diagnostics.Should().NotContain(x => x.Id == "ENUMCLGEN013");
        GetErrors(outputCompilation).Should().BeEmpty();

        GetGeneratedSource(result, "Consumer.CompileTimeIndexedEnum.g.cs")
            .Should().Contain("First.EnumIndex = 100;");
    }

    [Fact]
    public void When_CompileTimeIndexIsAssignedInValueInitializers_Then_ShouldReportErrorsAtValues()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(
                GenerateJsonConverter = false,
                IndexAssignmentMode = IndexAssignmentMode.CompileTime)]
            internal partial class CompileTimeIndexedEnum
            {
                public static CompileTimeIndexedEnum Property { get; } = new() { EnumIndex = 10 };
                public static readonly CompileTimeIndexedEnum Field = new() { EnumIndex = 20 };
            }
            """;

        var (result, _) = RunGenerator(source);

        var diagnostics = result.Diagnostics
            .Where(x => x.Id == "ENUMCLGEN017")
            .ToArray();

        diagnostics.Should().HaveCount(2);
        diagnostics.Should().OnlyContain(x => x.Severity == DiagnosticSeverity.Error);
        diagnostics.Select(x => x.GetMessage()).Should().BeEquivalentTo(
            "Enum Class value 'Property' on 'CompileTimeIndexedEnum' must not assign EnumIndex in its initializer when IndexAssignmentMode is CompileTime",
            "Enum Class value 'Field' on 'CompileTimeIndexedEnum' must not assign EnumIndex in its initializer when IndexAssignmentMode is CompileTime");
        diagnostics.Select(x => x.Location.SourceTree!.GetText().ToString(x.Location.SourceSpan))
            .Should().BeEquivalentTo(
                "public static CompileTimeIndexedEnum Property { get; } = new() { EnumIndex = 10 };",
                "Field = new() { EnumIndex = 20 }");
    }

    [Fact]
    public void When_RuntimeIndexIsAssignedInValueInitializer_Then_ShouldNotReportCompileTimeAssignmentError()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(
                GenerateJsonConverter = false,
                IndexAssignmentMode = IndexAssignmentMode.RuntimeAtValueInit)]
            internal partial class RuntimeIndexedEnum
            {
                public static RuntimeIndexedEnum Value { get; } = new() { EnumIndex = 10 };
            }
            """;

        var (result, outputCompilation) = RunGenerator(source);

        result.Diagnostics.Should().NotContain(x => x.Id == "ENUMCLGEN017");
        GetErrors(outputCompilation).Should().BeEmpty();
    }

    [Fact]
    public void When_RuntimeIndexDictionaryIsForced_Then_ShouldValidateAndCollectInOneDictionary()
    {
        const string source = """
            using EnumClasses;

            namespace Consumer;

            [EnumClass(
                GenerateJsonConverter = false,
                IndexAssignmentMode = IndexAssignmentMode.RuntimeAtValueInit,
                LookupMode = LookupMode.ForceDictionary)]
            internal partial class DictionaryRuntimeIndexedEnum
            {
                public static DictionaryRuntimeIndexedEnum Ten { get; } = new() { EnumIndex = 10 };
                public static DictionaryRuntimeIndexedEnum Twenty { get; } = new() { EnumIndex = 20 };
            }
            """;

        var (result, outputCompilation) = RunGenerator(source);

        GetErrors(outputCompilation).Should().BeEmpty();
        var generatedSource = GetGeneratedSource(result, "Consumer.DictionaryRuntimeIndexedEnum.g.cs");
        generatedSource.Should().Contain("_valuesByEnumIndex = CreateRuntimeIndexDictionary();");
        generatedSource.Should().Contain(
            "new System.Collections.Generic.Dictionary<int, DictionaryRuntimeIndexedEnum>(_allValues.Length)");
        generatedSource.Should().Contain("valuesByEnumIndex.TryAdd(value._enumIndex, value)");
        generatedSource.Should().Contain(
            "System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(valuesByEnumIndex)");
        generatedSource.Should().NotContain("new System.Collections.Generic.HashSet<int>()");
        generatedSource.Should().NotContain("ValidateRuntimeIndexes();");
    }

    [Fact]
    public void ConstructorsAndSerializedNameProperty_ShouldExposeConfiguredValues()
    {
        var marker = new global::EnumClasses.EnumClassValueAttribute();
        var indexed = new global::EnumClasses.EnumClassValueAttribute(4);
        var named = new global::EnumClasses.EnumClassValueAttribute(7, "seven");
        var propertyAssigned = new global::EnumClasses.EnumClassValueAttribute
        {
            SerializedName = "property-name"
        };

        marker.EnumIndex.Should().Be(0);
        marker.SerializedName.Should().BeNull();
        indexed.EnumIndex.Should().Be(4);
        indexed.SerializedName.Should().BeNull();
        named.EnumIndex.Should().Be(7);
        named.SerializedName.Should().Be("seven");
        propertyAssigned.EnumIndex.Should().Be(0);
        propertyAssigned.SerializedName.Should().Be("property-name");
    }

    private static (GeneratorRunResult Result, Compilation OutputCompilation) RunGenerator(string source)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var syntaxTree = CSharpSyntaxTree.ParseText(source, parseOptions);
        var referencePaths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Append(typeof(global::EnumClasses.EnumClassAttribute).Assembly.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        var compilation = CSharpCompilation.Create(
            assemblyName: "EnumClassValueAttributeTests",
            syntaxTrees: [syntaxTree],
            references: referencePaths.Select(path => MetadataReference.CreateFromFile(path)),
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new global::EnumClasses.SourceGenerators.EnumClassSourceGenerator().AsSourceGenerator()],
            parseOptions: parseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out var outputCompilation,
            out _);

        return (driver.GetRunResult().Results.Single(), outputCompilation);
    }

    private static string GetGeneratedSource(GeneratorRunResult result, string hintName)
        => result.GeneratedSources
            .Single(x => x.HintName == hintName)
            .SourceText
            .ToString();

    private static Diagnostic[] GetErrors(Compilation compilation)
        => compilation.GetDiagnostics()
            .Where(x => x.Severity == DiagnosticSeverity.Error)
            .ToArray();
}
