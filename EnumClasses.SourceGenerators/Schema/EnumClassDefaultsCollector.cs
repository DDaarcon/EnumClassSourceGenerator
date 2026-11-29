using EnumClasses.SourceGenerators.Configurations;
using EnumClasses.SourceGenerators.Diagnostics;
using EnumClasses.SourceGenerators.Schema.Help;
using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Linq;

namespace EnumClasses.SourceGenerators.Schema;

internal static class EnumClassDefaultsCollector
{
    internal record struct CollectResult(
        Configuration Configuration,
        Diagnostic[] DiagnosticReports);

    public static CollectResult Collect(IAssemblySymbol assemblySymbol)
    {
        var defaultValues = new Configuration(
            EnumClassDefaultsAttribute.DefaultGenerateJsonConverter,
            EnumClassDefaultsAttribute.DefaultGenerateRawEnum,
            EnumClassDefaultsAttribute.DefaultLookupMode,
            EnumClassDefaultsAttribute.DefaultConstructionRestrictionMode,
            EnumClassDefaultsAttribute.DefaultIndexAssignmentMode,
            EnumClassDefaultsAttribute.DefaultDocumentationMode);

        var attributes = assemblySymbol.GetAttributes();
        if (attributes.Length == 0)
            return new(defaultValues, []);

        var defaultsAttribute = attributes
            .Where(x => x.AttributeClass is not null)
            .FirstOrDefault(x
                => FullyQualifiedNamesComparer.AreEqual(
                    x.AttributeClass!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    SchemaConsts.AttributeNames.EnumClassDefaultsFullyQualified));
        if (defaultsAttribute is null)
            return new(defaultValues, []);

        var diagnostics = new List<Diagnostic>();

        var indexAssignmentMode = defaultsAttribute.NamedArguments
            .GetEnumProperty<IndexAssignmentMode>(nameof(EnumClassAttribute.IndexAssignmentMode));
        if (IsEnumArgumentOutOfBounds(defaultsAttribute, nameof(EnumClassAttribute.IndexAssignmentMode), indexAssignmentMode.HasValue))
            diagnostics.Add(
                EnumClassError.UnsupportedIndexAssignmentMode(
                    defaultsAttribute.GetNamedArgumentValueLocation(nameof(EnumClassAttribute.IndexAssignmentMode))));

        var lookupMode = defaultsAttribute.NamedArguments
            .GetEnumProperty<LookupMode>(nameof(EnumClassAttribute.LookupMode));
        if (IsEnumArgumentOutOfBounds(defaultsAttribute, nameof(EnumClassAttribute.LookupMode), lookupMode.HasValue))
            diagnostics.Add(
                EnumClassError.UnsupportedLookupMode(
                    defaultsAttribute.GetNamedArgumentValueLocation(nameof(EnumClassAttribute.LookupMode))));

        var constructionRestrictionMode = defaultsAttribute.NamedArguments
            .GetEnumProperty<ConstructionRestrictionMode>(nameof(EnumClassAttribute.ConstructionRestrictionMode));
        if (IsEnumArgumentOutOfBounds(defaultsAttribute, nameof(EnumClassAttribute.ConstructionRestrictionMode), constructionRestrictionMode.HasValue))
            diagnostics.Add(
                EnumClassError.UnsupportedConstructionRestrictionMode(
                    defaultsAttribute.GetNamedArgumentValueLocation(nameof(EnumClassAttribute.ConstructionRestrictionMode))));

        var documentationMode = defaultsAttribute.NamedArguments
            .GetEnumProperty<DocumentationMode>(nameof(EnumClassAttribute.DocumentationMode));
        if (IsEnumArgumentOutOfBounds(defaultsAttribute, nameof(EnumClassAttribute.DocumentationMode), documentationMode.HasValue))
            diagnostics.Add(
                EnumClassError.UnsupportedDocumentationMode(
                    defaultsAttribute.GetNamedArgumentValueLocation(nameof(EnumClassAttribute.DocumentationMode))));

        var newValues = new ConfigurationOverrides
        {
            GenerateJsonConverter = defaultsAttribute.NamedArguments.GetBooleanProperty(nameof(EnumClassAttribute.GenerateJsonConverter)),
            GenerateRawEnum = defaultsAttribute.NamedArguments.GetBooleanProperty(nameof(EnumClassAttribute.GenerateRawEnum)),
            LookupMode = lookupMode,
            ConstructionRestrictionMode = constructionRestrictionMode,
            IndexAssignmentMode = indexAssignmentMode,
            DocumentationMode = documentationMode
        };

        return new(ConfigurationComposer.Compose(newValues, defaultValues), diagnostics.ToArray());
    }

    private static bool IsEnumArgumentOutOfBounds(
        AttributeData attribute,
        string argumentName,
        bool isCorrectlyParsed)
    {
        var namedArgument = attribute.NamedArguments
            .FirstOrDefault(x => x.Key == argumentName);

        if (namedArgument.Key is null
            || isCorrectlyParsed
            || namedArgument.Value.Value is not int)
        {
            return false;
        }

        return true;
    }
}
