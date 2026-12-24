using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Validation.Helpers;

namespace SignalStore.Contracts.Functions.Helpers;

public static class ScriptNameRules
{
    static readonly string[] NamesReservedForTheGeneratedCode = ["context", "previous"];

    public static void RejectANameThatIsNotAnIdentifier(string name, string whatIsNamed)
    {
        if (!IsIdentifier(name))
        {
            throw new SignalStoreValidationException($"'{name}' is not a valid {whatIsNamed} name: use letters, digits or '_', starting with a letter or '_'.");
        }
    }

    public static void RejectANameThatDoesNotStartWithALowercaseLetter(string name, string whatIsNamed)
    {
        if (!char.IsLower(name[0]))
        {
            throw new SignalStoreValidationException($"The {whatIsNamed} '{name}' must start with a lowercase letter, so it never collides with the names scripts use, such as Platform and Time.");
        }
    }

    public static void RejectANameReservedForTheGeneratedCode(string name, string whatIsNamed)
    {
        if (NamesReservedForTheGeneratedCode.Contains(name, StringComparer.Ordinal))
        {
            throw new SignalStoreValidationException($"'{name}' is reserved and cannot be {whatIsNamed.WithItsArticle()} name.");
        }
    }

    static bool IsIdentifier(string name) =>
        name.Length > 0
        && (char.IsLetter(name[0]) || name[0] == '_')
        && name.All(static character => char.IsLetterOrDigit(character) || character == '_');
}
