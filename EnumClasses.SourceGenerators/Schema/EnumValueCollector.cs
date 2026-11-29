using EnumClasses.SourceGenerators.Configurations;
using EnumClasses.SourceGenerators.Diagnostics;
using EnumClasses.SourceGenerators.Schema.Help;
using EnumClasses.SourceGenerators.Templates;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;

namespace EnumClasses.SourceGenerators.Schema;

internal static class EnumValueCollector
{
    internal record struct CollectResult(
        Definition[] Definitions);



    /// <summary>Describes a candidate enum-class value found in the target declaration.</summary>
    /// <param name="InternalIndex">The zero-based position in source declaration order.</param>
    /// <param name="ResolvedIndex">Index value resolved either from increment by 1 or from value provided by the user</param>
    /// <param name="ExplicitIndex">Index value provided by the user using from a compile-time constants</param>
    /// <param name="ExplicitIndexAttributeLocation">Location of the attribute that provided <paramref name="ExplicitIndex"/>.</param>
    /// <param name="Name">The identifier as written in source.</param>
    /// <param name="NormalizedName">The identifier without contextual escaping, such as a leading <c>@</c>.</param>
    /// <param name="ExplicitSerializedName">The explicitly configured serialized name, or <see langword="null"/> to use the normalized member name.</param>
    /// <param name="Location">The source location of the declaration.</param>
    /// <param name="FullyQualifiedCustomType">The fully qualified derived type, or <see langword="null"/> for the enum-class type itself.</param>
    /// <param name="HasSharedExplicitIndex">Whether one explicit index is applied to multiple comma-separated values.</param>
    /// <param name="AssignsEnumIndexInInitializer">Whether the value's object initializer assigns <c>EnumIndex</c>.</param>
    /// <param name="DiagnosticReports">Diagnostics associated with the candidate.</param>
    internal record struct Definition(
        int InternalIndex,
        int? ResolvedIndex,
        int? ExplicitIndex,
        Location? ExplicitIndexAttributeLocation,
        string Name,
        string NormalizedName,
        string? ExplicitSerializedName,
        Location Location,
        string? FullyQualifiedCustomType,
        bool HasSharedExplicitIndex,
        bool AssignsEnumIndexInInitializer,
        IEnumerable<Diagnostic>? DiagnosticReports)
    {
        public readonly bool IsValid => !HasSharedExplicitIndex
            && (DiagnosticReports is null || !DiagnosticReports.Any(x => x.Severity is DiagnosticSeverity.Error));
    }


    public static CollectResult CollectDefinitions(TypeDeclarationSyntax component, SemanticModel semanticModel, CancellationToken token)
    {
        var fieldDefinitionsCollection = CollectFieldDefinitions(component, semanticModel, token);
        var propertyDefinitionsCollection = CollectPropertyDefinitions(component, semanticModel, token);

        var definitionsInDeclarationOrder = fieldDefinitionsCollection
            .Concat(propertyDefinitionsCollection)
            .OrderBy(definition => definition.Location.SourceSpan.Start)
            .ToArray();

        // A direct alias is only invalid when its target is also a collected value, so diagnose it
        // after both fields and properties have been collected into one candidate set.
        AddDirectAliasInitializerDiagnostics(definitionsInDeclarationOrder, component.Identifier.ValueText);

        var definitions = ConstructUnresolvedDefinitions(definitionsInDeclarationOrder);
        AddSerializedNameCollisionDiagnostics(definitions, component.Identifier.ValueText);

        return new CollectResult(definitions);
    }

    public static CollectResult ResolveIndexes(CollectResult collectedValues, Configuration configuration, string declarationName)
        => new(configuration.IndexAssignmentMode is IndexAssignmentMode.CompileTime
            ? ConstructDefinitionsWithCompileTimeIndexes(collectedValues.Definitions, declarationName)
            : ConstructDefinitionsWithRuntimeIndexes(collectedValues.Definitions));


    private static readonly SyntaxKind[] _requiredModifiersForEnumProperties = [
        SyntaxKind.PublicKeyword,
        SyntaxKind.StaticKeyword
    ];
    private static CollectedValueData[] CollectPropertyDefinitions(TypeDeclarationSyntax component, SemanticModel semanticModel, CancellationToken token)
    {
        var componentTypeSymbol = (ITypeSymbol)semanticModel.GetDeclaredSymbol(component)!;
        var declarationName = component.Identifier.ValueText;

        var valuesData = component.ChildNodes()
            .Where(x => x.IsKind(SyntaxKind.PropertyDeclaration))
            .OfType<PropertyDeclarationSyntax>()
            .Where(propertySyntax =>
            {
                if (propertySyntax.AttributeLists.TryGetByName(SchemaConsts.AttributeNames.EnumClassIgnoreFullyQualified, semanticModel, token, out _))
                    return false;

                var fieldTokenKinds = propertySyntax.ChildTokens().Select(x => x.Kind());
                return _requiredModifiersForEnumProperties.All(xx => fieldTokenKinds.Contains(xx));
            })
            .Select(propertySyntax =>
            {
                var (valueAttribute, valueAttributeDefinition) = CollectEnumClassValueAttribute(
                    attributes: propertySyntax.AttributeLists,
                    semanticModel,
                    token);


                var fieldType = propertySyntax.Type;
                ITypeSymbol fieldTypeSymbol = semanticModel.GetTypeInfo(fieldType, token).Type!;

                var name = propertySyntax.Identifier.Text;
                var normalizedName = propertySyntax.Identifier.ValueText;
                var location = propertySyntax.GetLocation();

                var reports = new List<Diagnostic>();

                var isNameNotReserved = !EnumClassDeclarationTemplate.CheckIfNameIsReserved(name)
                    && !EnumClassDeclarationTemplate.CheckIfNameIsReserved(normalizedName);
                if (!isNameNotReserved)
                    reports.Add(EnumClassError.ReservedKeywordUsedForValue(location, name, declarationName));

                var areAccessorsCorrect = IsInitializedGetOnlyAutoProperty(propertySyntax);
                if (!areAccessorsCorrect)
                    reports.Add(EnumClassError.InvalidEnumValueAccessors(location, name, declarationName));

                var isOfMainType = SymbolEqualityComparer.Default.Equals(fieldTypeSymbol, componentTypeSymbol);

                var isOfMainOrDerivedType = isOfMainType || IsAssignable(fieldTypeSymbol, componentTypeSymbol, semanticModel);
                if (!isOfMainOrDerivedType)
                    reports.Add(EnumClassError.InvalidEnumValueType(location, name, declarationName, valueTypeName: fieldTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));

                var initializer = propertySyntax.Initializer?.Value;
                if (IsObviouslyNullInitializer(initializer, semanticModel, token))
                    reports.Add(EnumClassError.NullEnumValueInitializer(
                        initializer?.GetLocation(),
                        normalizedName,
                        declarationName));

                return new CollectedValueData(
                    Name: name,
                    NormalizedName: normalizedName,
                    SerializedName: valueAttributeDefinition.SerializedName,
                    ExplicitIndex: valueAttributeDefinition.EnumIndex,
                    ExplicitIndexAttributeLocation: valueAttributeDefinition.EnumIndex.HasValue ? valueAttribute!.GetLocation() : null,
                    Location: location,
                    FullyQualifiedCustomType: !isOfMainType ? fieldTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) : null,
                    HasSharedExplicitIndex: false,
                    AssignsEnumIndexInInitializer: AssignsEnumIndex(propertySyntax.Initializer),
                    DirectAliasTargetName: GetDirectAliasTargetName(initializer, componentTypeSymbol, semanticModel, token),
                    InitializerLocation: initializer?.GetLocation(),
                    DiagnosticReports: reports);
            })
            .ToArray();

        return valuesData;

        static bool IsInitializedGetOnlyAutoProperty(
            PropertyDeclarationSyntax property)
        {
            if (property.Initializer is null ||
                property.ExpressionBody is not null ||
                property.AccessorList is null)
            {
                return false;
            }

            var accessors = property.AccessorList.Accessors;

            if (accessors.Count != 1)
                return false;

            var getter = accessors[0];

            return getter.IsKind(SyntaxKind.GetAccessorDeclaration) &&
                   getter.Body is null &&
                   getter.ExpressionBody is null &&
                   getter.SemicolonToken.IsKind(SyntaxKind.SemicolonToken);
        }
    }


    private static readonly SyntaxKind[] _requiredModifiersForEnumFields = [
        SyntaxKind.PublicKeyword,
        SyntaxKind.ReadOnlyKeyword,
        SyntaxKind.StaticKeyword
    ];
    private static CollectedValueData[] CollectFieldDefinitions(TypeDeclarationSyntax component, SemanticModel semanticModel, CancellationToken token)
    {
        var componentTypeSymbol = (ITypeSymbol)semanticModel.GetDeclaredSymbol(component)!;
        var declarationName = component.Identifier.ValueText;

        var valuesData = component.ChildNodes()
            .Where(x => x.IsKind(SyntaxKind.FieldDeclaration))
            .OfType<FieldDeclarationSyntax>()
            .Where(fieldSyntax =>
            {
                if (fieldSyntax.AttributeLists.TryGetByName(SchemaConsts.AttributeNames.EnumClassIgnoreFullyQualified, semanticModel, token, out _))
                    return false;

                var fieldTokenKinds = fieldSyntax.ChildTokens().Select(x => x.Kind());
                return _requiredModifiersForEnumFields.All(xx => fieldTokenKinds.Contains(xx));
            })
            .SelectMany(fieldSyntax =>
            {
                var (valueAttribute, valueAttributeDefinition) = CollectEnumClassValueAttribute(
                    attributes: fieldSyntax.AttributeLists,
                    semanticModel,
                    token);

                var hasSharedExplicitIndex = valueAttributeDefinition.EnumIndex.HasValue
                    && fieldSyntax.Declaration.Variables.Count > 1;

                var fieldType = fieldSyntax.Declaration.Type;
                ITypeSymbol fieldTypeSymbol = semanticModel.GetTypeInfo(fieldType, token).Type!;

                return fieldSyntax.Declaration.Variables.Select((variable, variableIndex) =>
                {
                    var name = variable.Identifier.Text;
                    var normalizedName = variable.Identifier.ValueText;
                    var location = variable.GetLocation();


                    var reports = new List<Diagnostic>();

                    var isNameNotReserved = !EnumClassDeclarationTemplate.CheckIfNameIsReserved(name)
                        && !EnumClassDeclarationTemplate.CheckIfNameIsReserved(normalizedName);
                    if (!isNameNotReserved)
                        reports.Add(EnumClassError.ReservedKeywordUsedForValue(location, name, declarationName));

                    if (variable.Initializer is null)
                        reports.Add(EnumClassError.UninitializedEnumValueField(location, name, declarationName));

                    var isOfMainType = SymbolEqualityComparer.Default.Equals(fieldTypeSymbol, componentTypeSymbol);

                    var isOfMainOrDerivedType = isOfMainType || IsAssignable(fieldTypeSymbol, componentTypeSymbol, semanticModel);
                    if (!isOfMainOrDerivedType)
                        reports.Add(EnumClassError.InvalidEnumValueType(location, name, declarationName, valueTypeName: fieldTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));

                    if (hasSharedExplicitIndex && variableIndex == 0)
                        reports.Add(EnumClassError.ExplicitIndexCannotBeSharedByMultipleFields(valueAttribute!.GetLocation()));

                    var initializer = variable.Initializer?.Value;
                    if (IsObviouslyNullInitializer(initializer, semanticModel, token))
                        reports.Add(EnumClassError.NullEnumValueInitializer(
                            initializer?.GetLocation(),
                            normalizedName,
                            declarationName));

                    return new CollectedValueData(
                        Name: name,
                        NormalizedName: normalizedName,
                        SerializedName: valueAttributeDefinition.SerializedName,
                        ExplicitIndex: valueAttributeDefinition.EnumIndex,
                        ExplicitIndexAttributeLocation: valueAttributeDefinition.EnumIndex.HasValue ? valueAttribute!.GetLocation() : null,
                        Location: location,
                        FullyQualifiedCustomType: !isOfMainType ? fieldTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) : null,
                        HasSharedExplicitIndex: hasSharedExplicitIndex,
                        AssignsEnumIndexInInitializer: AssignsEnumIndex(variable.Initializer),
                        DirectAliasTargetName: GetDirectAliasTargetName(initializer, componentTypeSymbol, semanticModel, token),
                        InitializerLocation: initializer?.GetLocation(),
                        DiagnosticReports: reports);
                });
            })
            .ToArray();

        return valuesData;
    }


    private static bool IsAssignable(ITypeSymbol fieldType, ITypeSymbol baseType, SemanticModel semanticModel)
    {
        var compilation = semanticModel.Compilation;
        var conversion = compilation.ClassifyConversion(fieldType, baseType);

        return conversion.Exists && conversion.IsImplicit;
    }

    private static bool AssignsEnumIndex(EqualsValueClauseSyntax? initializer)
    {
        var objectInitializer = initializer?.Value switch
        {
            ObjectCreationExpressionSyntax objectCreation => objectCreation.Initializer,
            ImplicitObjectCreationExpressionSyntax implicitObjectCreation => implicitObjectCreation.Initializer,
            _ => null
        };

        return objectInitializer?.Expressions
            .OfType<AssignmentExpressionSyntax>()
            .Any(assignment => assignment.Left switch
            {
                IdentifierNameSyntax identifier => identifier.Identifier.ValueText == "EnumIndex",
                MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText == "EnumIndex",
                _ => false
            }) is true;
    }

    private static bool IsObviouslyNullInitializer(
        ExpressionSyntax? initializer,
        SemanticModel semanticModel,
        CancellationToken token)
    {
        if (initializer is null)
            return false;

        var constantValue = semanticModel.GetConstantValue(initializer, token);
        return constantValue.HasValue && constantValue.Value is null;
    }

    private static string? GetDirectAliasTargetName(
        ExpressionSyntax? initializer,
        ITypeSymbol componentTypeSymbol,
        SemanticModel semanticModel,
        CancellationToken token)
    {
        if (initializer is null)
            return null;

        while (true)
        {
            initializer = initializer switch
            {
                ParenthesizedExpressionSyntax parenthesized => parenthesized.Expression,
                CastExpressionSyntax cast => cast.Expression,
                PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression) => postfix.Operand,
                _ => initializer
            };

            if (initializer is not ParenthesizedExpressionSyntax
                && initializer is not CastExpressionSyntax
                && !(initializer is PostfixUnaryExpressionSyntax remainingPostfix
                    && remainingPostfix.IsKind(SyntaxKind.SuppressNullableWarningExpression)))
            {
                break;
            }
        }

        var symbol = semanticModel.GetSymbolInfo(initializer, token).Symbol;
        if (symbol is not IFieldSymbol && symbol is not IPropertySymbol)
            return null;

        return SymbolEqualityComparer.Default.Equals(symbol.ContainingType, componentTypeSymbol)
            ? symbol.Name
            : null;
    }


    private static (AttributeSyntax? Syntax, EnumValueAttributeCollector.Definition Definition) CollectEnumClassValueAttribute(
        SyntaxList<AttributeListSyntax> attributes,
        SemanticModel semanticModel,
        CancellationToken token)
    {
        var attributeSyntax = attributes.GetByName(
            SchemaConsts.AttributeNames.EnumClassValueFullyQualified,
            semanticModel,
            token);

        if (attributeSyntax is null)
            return (null, new EnumValueAttributeCollector.Definition());

        return (
            Syntax: attributeSyntax,
            Definition: EnumValueAttributeCollector.Collect(
                attributeSyntax,
                semanticModel,
                token)
        );
    }




    private static Definition[] ConstructDefinitionsWithCompileTimeIndexes(Definition[] data, string declarationName)
    {
        var definitions = new Definition[data.Length];

        var internalIndexCounter = 0; // equivalent to array indexer

        var internalIndexesPerResolvedIndex = new Dictionary<int, List<int>>(data.Length);
        var resolvedIndexesInInternalIndexOrder = new int[data.Length];
        int resolvedIndexCounter = 0;

        while (internalIndexCounter < data.Length)
        {
            var valueData = data[internalIndexCounter];

            if (valueData.ExplicitIndex.HasValue)
            {
                resolvedIndexCounter = valueData.ExplicitIndex.Value;
            }

            if (valueData.HasSharedExplicitIndex)
            {
                resolvedIndexesInInternalIndexOrder[internalIndexCounter] = resolvedIndexCounter;
            }
            else if (internalIndexesPerResolvedIndex.ContainsKey(resolvedIndexCounter))
            {
                internalIndexesPerResolvedIndex[resolvedIndexCounter].Add(internalIndexCounter);
            }
            else
            {
                internalIndexesPerResolvedIndex[resolvedIndexCounter] = [internalIndexCounter];
            }

            resolvedIndexesInInternalIndexOrder[internalIndexCounter] = resolvedIndexCounter;


            internalIndexCounter++;

            if (resolvedIndexCounter < int.MaxValue)
                resolvedIndexCounter++;
        }

        internalIndexCounter = 0;

        while (internalIndexCounter < data.Length)
        {
            var valueData = data[internalIndexCounter];

            if (valueData.AssignsEnumIndexInInitializer)
            {
                var reports = valueData.DiagnosticReports?.ToList() ?? [];
                reports.Add(EnumClassError.EnumIndexAssignedInCompileTimeValueInitializer(
                    valueData.Location,
                    valueData.NormalizedName,
                    declarationName));
                valueData = valueData with { DiagnosticReports = reports };
            }

            var resolvedIndex = resolvedIndexesInInternalIndexOrder[internalIndexCounter];
            if (valueData.HasSharedExplicitIndex)
            {
                definitions[internalIndexCounter] = valueData with { ResolvedIndex = resolvedIndex };
                internalIndexCounter++;
                continue;
            }

            var collidingInternalIndexes = internalIndexesPerResolvedIndex[resolvedIndex];

            if (collidingInternalIndexes.Count > 1)
            {
                var collidingDefinitionsNames = collidingInternalIndexes.Where(x => x != internalIndexCounter)
                    .Select(collidingInternalIndex => data[collidingInternalIndex].NormalizedName);

                var reports = valueData.DiagnosticReports?.ToList() ?? [];
                reports.Add(EnumClassError.CollidingEnumIndexes(
                    valueData.Location,
                    declarationName,
                    valueData.NormalizedName,
                    string.Join(", ", collidingDefinitionsNames)));
                valueData = valueData with { DiagnosticReports = reports };
            }

            definitions[internalIndexCounter] = valueData with { ResolvedIndex = resolvedIndex };

            internalIndexCounter++;
        }

        return definitions;
    }

    private static Definition[] ConstructDefinitionsWithRuntimeIndexes(Definition[] data)
    {
        var definitions = new Definition[data.Length];

        var internalIndexCounter = 0; // equivalent to array indexer

        while (internalIndexCounter < data.Length)
        {
            var valueData = data[internalIndexCounter];
            if (valueData.ExplicitIndex.HasValue && !valueData.HasSharedExplicitIndex)
            {
                var reports = valueData.DiagnosticReports?.ToList() ?? [];
                reports.Add(EnumClassWarning.IndexProvidedToTheAttributeWillBeIgnoredForRuntimeIndexes(
                    valueData.ExplicitIndexAttributeLocation));
                valueData = valueData with { DiagnosticReports = reports };
            }

            definitions[internalIndexCounter] = valueData with { ResolvedIndex = null };

            internalIndexCounter++;
        }

        return definitions;
    }

    private static void AddSerializedNameCollisionDiagnostics(Definition[] definitions, string declarationName)
    {
        var definitionIndexesBySerializedName = new Dictionary<string, List<int>>(
            definitions.Length,
            StringComparer.Ordinal);

        for (var definitionIndex = 0; definitionIndex < definitions.Length; definitionIndex++)
        {
            var definition = definitions[definitionIndex];
            var serializedName = definition.ExplicitSerializedName ?? definition.NormalizedName;

            if (!definitionIndexesBySerializedName.TryGetValue(serializedName, out var indexes))
            {
                indexes = [];
                definitionIndexesBySerializedName.Add(serializedName, indexes);
            }

            indexes.Add(definitionIndex);
        }

        foreach (var definitionsBySerializedName in definitionIndexesBySerializedName)
        {
            var serializedName = definitionsBySerializedName.Key;
            var collidingDefinitionIndexes = definitionsBySerializedName.Value;

            if (collidingDefinitionIndexes.Count < 2)
                continue;

            foreach (var definitionIndex in collidingDefinitionIndexes)
            {
                var definition = definitions[definitionIndex];
                var collidingValueNames = collidingDefinitionIndexes
                    .Where(index => index != definitionIndex)
                    .Select(index => definitions[index].NormalizedName);
                var reports = definition.DiagnosticReports?.ToList() ?? [];
                reports.Add(EnumClassError.CollidingSerializedNames(
                    definition.Location,
                    declarationName,
                    definition.NormalizedName,
                    serializedName,
                    string.Join(", ", collidingValueNames)));
                definitions[definitionIndex] = definition with { DiagnosticReports = reports };
            }
        }
    }

    private static void AddDirectAliasInitializerDiagnostics(CollectedValueData[] values, string declarationName)
    {
        var declaredValueNames = new HashSet<string>(
            values.Select(static value => value.NormalizedName),
            StringComparer.Ordinal);

        for (var valueIndex = 0; valueIndex < values.Length; valueIndex++)
        {
            var value = values[valueIndex];
            var reports = value.DiagnosticReports;

            if (value.DirectAliasTargetName is not null
                && declaredValueNames.Contains(value.DirectAliasTargetName))
            {
                reports ??= [];
                reports.Add(EnumClassError.AliasedEnumValueInitializer(
                    value.InitializerLocation,
                    value.NormalizedName,
                    declarationName,
                    value.DirectAliasTargetName));
            }

            values[valueIndex] = value with { DiagnosticReports = reports };
        }
    }

    private static Definition[] ConstructUnresolvedDefinitions(CollectedValueData[] data)
    {
        var definitions = new Definition[data.Length];

        for (var internalIndex = 0; internalIndex < data.Length; internalIndex++)
        {
            var valueData = data[internalIndex];
            definitions[internalIndex] = new Definition(
                InternalIndex: internalIndex,
                ResolvedIndex: null,
                ExplicitIndex: valueData.ExplicitIndex,
                ExplicitIndexAttributeLocation: valueData.ExplicitIndexAttributeLocation,
                Name: valueData.Name,
                NormalizedName: valueData.NormalizedName,
                ExplicitSerializedName: valueData.SerializedName,
                Location: valueData.Location,
                FullyQualifiedCustomType: valueData.FullyQualifiedCustomType,
                HasSharedExplicitIndex: valueData.HasSharedExplicitIndex,
                AssignsEnumIndexInInitializer: valueData.AssignsEnumIndexInInitializer,
                DiagnosticReports: valueData.DiagnosticReports);
        }

        return definitions;
    }




    private record struct CollectedValueData(
        string Name,
        string NormalizedName,
        string? SerializedName,
        int? ExplicitIndex,
        Location? ExplicitIndexAttributeLocation,
        Location Location,
        string? FullyQualifiedCustomType,
        bool HasSharedExplicitIndex,
        bool AssignsEnumIndexInInitializer,
        string? DirectAliasTargetName,
        Location? InitializerLocation,
        List<Diagnostic>? DiagnosticReports);
}
