using EnumClasses;
using FluentAssertions;

namespace EnumClassSourceGenerator.UnitTests.Tests.Core;

public class DeclaredValueValidationTests
{
    [Fact]
    public void When_InitializerIndirectlyReturnsAnotherValue_Then_TypeInitializationShouldFail()
    {
        var action = () => IndirectAliasEnum.AllValues;

        action.Should()
            .Throw<TypeInitializationException>()
            .WithInnerException<InvalidOperationException>()
            .WithMessage("*'One' and 'Alias'*must reference distinct instances*");
    }

    [Fact]
    public void When_InitializerIndirectlyReturnsNull_Then_TypeInitializationShouldFail()
    {
        var action = () => IndirectNullEnum.AllValues;

        action.Should()
            .Throw<TypeInitializationException>()
            .WithInnerException<InvalidOperationException>()
            .WithMessage("*'Broken'*must not be null*");
    }
}

[EnumClass(GenerateJsonConverter = false)]
internal partial class IndirectAliasEnum
{
    public static readonly IndirectAliasEnum One = new();
    public static readonly IndirectAliasEnum Alias = GetOne();

    private static IndirectAliasEnum GetOne() => One;
}

[EnumClass(GenerateJsonConverter = false)]
internal partial class IndirectNullEnum
{
    public static readonly IndirectNullEnum Broken = GetNull();

    private static IndirectNullEnum GetNull() => null!;
}
