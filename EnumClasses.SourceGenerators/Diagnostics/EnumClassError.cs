using Microsoft.CodeAnalysis;

namespace EnumClasses.SourceGenerators.Diagnostics;

internal static class EnumClassError
{
    public static Diagnostic InvalidEnumValueType(Location? valueLocation, string valueName, string declarationaName, string valueTypeName)
        => Diagnostic.Create(InvalidEnumValueTypeDescriptor, valueLocation, valueName, declarationaName, valueTypeName);
    public static readonly DiagnosticDescriptor InvalidEnumValueTypeDescriptor =
        new(
            id: "ENUMCLGEN001",
            title: "Invalid type of a Enum Class Value field/property",
            messageFormat: "Type '{2}' of '{0}' is not assignable to '{1}'",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);


    public static Diagnostic InvalidEnumValueAccessors(Location? valueLocation, string valueName, string declarationaName)
        => Diagnostic.Create(InvalidEnumValueAccessorsDescriptor, valueLocation, valueName, declarationaName);
    public static readonly DiagnosticDescriptor InvalidEnumValueAccessorsDescriptor =
        new(
            id: "ENUMCLGEN002",
            title: "Invalid accessors for a Enum Class Value property",
            messageFormat: "'{0}' on '{1}' has invalid property accessors, it has to have a getter and must not have an 'init' nor 'set' setter",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);


    public static Diagnostic NamespaceNotFound(Location? declarationLocation, string declarationName)
        => Diagnostic.Create(NamespaceNotFoundDescriptor, declarationLocation, declarationName);
    public static readonly DiagnosticDescriptor NamespaceNotFoundDescriptor =
        new(
            id: "ENUMCLGEN003",
            title: "Enum Class has to be defined in a namespace",
            messageFormat: "Enum Class '{0}' is not defined in a namespace",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);


    public static Diagnostic InvalidModifiers(Location? declarationLocation, string declarationName)
        => Diagnostic.Create(InvalidModifiersDescriptor, declarationLocation, declarationName);
    public static readonly DiagnosticDescriptor InvalidModifiersDescriptor =
        new(
            id: "ENUMCLGEN004",
            title: "Enum Class has to be either public, internal, protected or private",
            messageFormat: "Enum Class '{0}' has invalid access modifiers",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);


    public static Diagnostic UnexpectedException(Location? location, string message, string declarationName)
        => Diagnostic.Create(UnexpectedExceptionDescriptor, location, message, declarationName);
    public static readonly DiagnosticDescriptor UnexpectedExceptionDescriptor =
        new(
            id: "ENUMCLGEN005",
            title: "Unhandled exception",
            messageFormat: "Unhandled exception when generating Enum Class '{1}': {0}",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);


    public static Diagnostic NestedTypeNotSupported(Location? declarationLocation, string declarationaName)
        => Diagnostic.Create(NestedTypeNotSupportedDescriptor, declarationLocation, declarationaName);
    public static readonly DiagnosticDescriptor NestedTypeNotSupportedDescriptor =
        new(
            id: "ENUMCLGEN006",
            title: "Nested Enum Classes are not supported",
            messageFormat: "Enum Class '{0}' is nested inside another type. Move it to namespace scope.",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);


    public static Diagnostic GenericTypeNotSupported(Location? declarationLocation, string declarationaName)
        => Diagnostic.Create(GenericTypeNotSupportedDescriptor, declarationLocation, declarationaName);
    public static readonly DiagnosticDescriptor GenericTypeNotSupportedDescriptor =
        new(
            id: "ENUMCLGEN007",
            title: "Generic Enum Classes are not supported",
            messageFormat: "Enum Class '{0}' has type parameters. Generic enum classes are not currently supported.",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);


    public static Diagnostic ReservedKeywordUsedForValue(Location? valueLocation, string valueName, string declarationaName)
        => Diagnostic.Create(ReservedKeywordUsedForValueDescriptor, valueLocation, valueName, declarationaName);
    public static readonly DiagnosticDescriptor ReservedKeywordUsedForValueDescriptor =
        new(
            id: "ENUMCLGEN008",
            title: "The name of an Enum Class value collides with generated code",
            messageFormat: "The name '{0}' on Enum Class '{1}' collides with generated code and can not be used for a value name",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);


    public static Diagnostic NonPrivateConstructorOnRestrictedEnumClass(Location? constructorLocation, string declarationName)
        => Diagnostic.Create(NonPrivateConstructorOnRestrictedEnumClassDescriptor, constructorLocation, declarationName);
    public static readonly DiagnosticDescriptor NonPrivateConstructorOnRestrictedEnumClassDescriptor =
        new(
            id: "ENUMCLGEN009",
            title: "Restricted Enum Class constructors must be private or protected",
            messageFormat: "Constructor on Enum Class '{0}' must be private or protected when ConstructionRestrictionMode is not Off",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);


    public static Diagnostic UninitializedEnumValueField(Location? valueLocation, string valueName, string declarationName)
        => Diagnostic.Create(UninitializedEnumValueFieldDescriptor, valueLocation, valueName, declarationName);
    public static readonly DiagnosticDescriptor UninitializedEnumValueFieldDescriptor =
        new(
            id: "ENUMCLGEN010",
            title: "Enum Class value fields must be initialized",
            messageFormat: "Enum Class value field '{0}' on '{1}' must have an initializer",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic ValuesDeclaredInMultiplePartialDeclarations(Location? declarationLocation, string declarationName)
        => Diagnostic.Create(ValuesDeclaredInMultiplePartialDeclarationsDescriptor, declarationLocation, declarationName);
    public static readonly DiagnosticDescriptor ValuesDeclaredInMultiplePartialDeclarationsDescriptor =
        new(
            id: "ENUMCLGEN011",
            title: "Enum Class values must be declared in one partial declaration",
            messageFormat: "Enum Class '{0}' declares values in multiple partial declarations; move all values into a single declaration",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic CollidingEnumIndexes(Location? valueLocation, string declarationName, string valueName, string collidingValuesList)
        => Diagnostic.Create(CollidingEnumIndexesDescriptor, valueLocation, declarationName, valueName, collidingValuesList);
    public static readonly DiagnosticDescriptor CollidingEnumIndexesDescriptor =
        new(
            id: "ENUMCLGEN012",
            title: "Enum Class values' indexes must be unique",
            messageFormat: "Enum Class '{0}' value '{1}' has the same index as '{2}'",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic ExplicitIndexCannotBeSharedByMultipleFields(Location? attributeLocation)
        => Diagnostic.Create(ExplicitIndexCannotBeSharedByMultipleFieldsDescriptor, attributeLocation);
    public static readonly DiagnosticDescriptor ExplicitIndexCannotBeSharedByMultipleFieldsDescriptor =
        new(
            id: "ENUMCLGEN014",
            title: "An explicit Enum Class index applies to exactly one value",
            messageFormat: "EnumClassValueAttribute with an index cannot be applied to a field declaration containing multiple values; split the values into separate declarations",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic UnsupportedIndexAssignmentMode(Location? valueLocation)
        => Diagnostic.Create(UnsupportedIndexAssignmentModeDescriptor, valueLocation);
    public static readonly DiagnosticDescriptor UnsupportedIndexAssignmentModeDescriptor =
        new(
            id: "ENUMCLGEN016",
            title: "Unsupported index assignment mode",
            messageFormat: "Value for IndexAssignmentMode is incorrect",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic UnsupportedLookupMode(Location? valueLocation)
        => Diagnostic.Create(UnsupportedLookupModeDescriptor, valueLocation);
    public static readonly DiagnosticDescriptor UnsupportedLookupModeDescriptor =
        new(
            id: "ENUMCLGEN027",
            title: "Unsupported lookup mode",
            messageFormat: "Value for LookupMode is incorrect",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic UnsupportedConstructionRestrictionMode(Location? valueLocation)
        => Diagnostic.Create(UnsupportedConstructionRestrictionModeDescriptor, valueLocation);
    public static readonly DiagnosticDescriptor UnsupportedConstructionRestrictionModeDescriptor =
        new(
            id: "ENUMCLGEN028",
            title: "Unsupported construction restriction mode",
            messageFormat: "Value for ConstructionRestrictionMode is incorrect",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic UnsupportedDocumentationMode(Location? valueLocation)
        => Diagnostic.Create(UnsupportedDocumentationModeDescriptor, valueLocation);
    public static readonly DiagnosticDescriptor UnsupportedDocumentationModeDescriptor =
        new(
            id: "ENUMCLGEN029",
            title: "Unsupported documentation mode",
            messageFormat: "Value for DocumentationMode is incorrect",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic EnumIndexAssignedInCompileTimeValueInitializer(Location? valueLocation, string valueName, string declarationName)
        => Diagnostic.Create(EnumIndexAssignedInCompileTimeValueInitializerDescriptor, valueLocation, valueName, declarationName);
    public static readonly DiagnosticDescriptor EnumIndexAssignedInCompileTimeValueInitializerDescriptor =
        new(
            id: "ENUMCLGEN017",
            title: "Compile-time EnumIndex must not be assigned in a value initializer",
            messageFormat: "Enum Class value '{0}' on '{1}' must not assign EnumIndex in its initializer when IndexAssignmentMode is CompileTime",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic JsonConverterUnavailable(
        Location? attributeLocation,
        string declarationName)
        => Diagnostic.Create(JsonConverterUnavailableDescriptor, attributeLocation, declarationName);

    public static readonly DiagnosticDescriptor JsonConverterUnavailableDescriptor =
        new(
            id: "ENUMCLGEN019",
            title: "JSON converter generation is unavailable",
            messageFormat: "Enum Class '{0}' enables JSON converter generation, but it requires C# 7.2 or later and compatible System.Text.Json and span APIs. Disable GenerateJsonConverter or update the consumer language version and framework references.",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic PartialModifierRequired(Location? declarationLocation, string declarationName)
        => Diagnostic.Create(PartialModifierRequiredDescriptor, declarationLocation, declarationName);

    public static readonly DiagnosticDescriptor PartialModifierRequiredDescriptor =
        new(
            id: "ENUMCLGEN020",
            title: "Enum Classes must be partial",
            messageFormat: "Enum Class '{0}' must be declared partial",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic ContainerPartialModifierRequired(
        Location? containerLocation,
        string containerName,
        string declarationName)
        => Diagnostic.Create(
            ContainerPartialModifierRequiredDescriptor,
            containerLocation,
            containerName,
            declarationName);

    public static readonly DiagnosticDescriptor ContainerPartialModifierRequiredDescriptor =
        new(
            id: "ENUMCLGEN021",
            title: "Enum Class container types must be partial",
            messageFormat: "Container type '{0}' of Enum Class '{1}' must be declared partial",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic InvalidContainerType(
        Location? containerLocation,
        string containerName,
        string declarationName)
        => Diagnostic.Create(
            InvalidContainerTypeDescriptor,
            containerLocation,
            containerName,
            declarationName);

    public static readonly DiagnosticDescriptor InvalidContainerTypeDescriptor =
        new(
            id: "ENUMCLGEN022",
            title: "Enum Class container type is invalid",
            messageFormat: "Container type '{0}' of Enum Class '{1}' has an invalid type declaration",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic GenericContainerTypeNotSupported(
        Location? containerLocation,
        string containerName,
        string declarationName)
        => Diagnostic.Create(
            GenericContainerTypeNotSupportedDescriptor,
            containerLocation,
            containerName,
            declarationName);

    public static readonly DiagnosticDescriptor GenericContainerTypeNotSupportedDescriptor =
        new(
            id: "ENUMCLGEN023",
            title: "Enum Classes cannot be contained in generic types",
            messageFormat: "Enum Class '{1}' cannot be contained in generic type '{0}'",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic CollidingSerializedNames(
        Location? valueLocation,
        string declarationName,
        string valueName,
        string serializedName,
        string collidingValuesList)
        => Diagnostic.Create(
            CollidingSerializedNamesDescriptor,
            valueLocation,
            declarationName,
            valueName,
            serializedName,
            collidingValuesList);

    public static readonly DiagnosticDescriptor CollidingSerializedNamesDescriptor =
        new(
            id: "ENUMCLGEN024",
            title: "Enum Class values' serialized names must be unique",
            messageFormat: "Enum Class '{0}' value '{1}' uses serialized name '{2}', which is also used by '{3}'",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic NullEnumValueInitializer(
        Location? initializerLocation,
        string valueName,
        string declarationName)
        => Diagnostic.Create(
            NullEnumValueInitializerDescriptor,
            initializerLocation,
            valueName,
            declarationName);

    public static readonly DiagnosticDescriptor NullEnumValueInitializerDescriptor =
        new(
            id: "ENUMCLGEN025",
            title: "Enum Class values must not be null",
            messageFormat: "Enum Class value '{0}' on '{1}' is initialized to null or default",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

    public static Diagnostic AliasedEnumValueInitializer(
        Location? initializerLocation,
        string valueName,
        string declarationName,
        string aliasedValueName)
        => Diagnostic.Create(
            AliasedEnumValueInitializerDescriptor,
            initializerLocation,
            valueName,
            declarationName,
            aliasedValueName);

    public static readonly DiagnosticDescriptor AliasedEnumValueInitializerDescriptor =
        new(
            id: "ENUMCLGEN026",
            title: "Enum Class values must be distinct instances",
            messageFormat: "Enum Class value '{0}' on '{1}' directly aliases declared value '{2}'; each value must be a distinct instance",
            category: DiagnosticsShared.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);
}
