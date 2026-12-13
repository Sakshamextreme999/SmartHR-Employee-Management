using System.Security.Cryptography;

namespace SmartHR.API.Services;

/// <summary>
/// Generates high-entropy temporary passwords for HR accounts.
/// </summary>
public static class PasswordGenerator
{
    private const string Uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lowercase = "abcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!@#$%^&*";

    private const string AllCharacters =
        Uppercase + Lowercase + Digits + Symbols;

    public static string Generate(int length = 14)
    {
        if (length < 8)
        {
            length = 8;
        }

        var characters = new char[length];

        // Guarantee at least one character from each category.
        characters[0] = Pick(Uppercase);
        characters[1] = Pick(Lowercase);
        characters[2] = Pick(Digits);
        characters[3] = Pick(Symbols);

        for (var i = 4; i < length; i++)
        {
            characters[i] = Pick(AllCharacters);
        }

        // Fisher-Yates shuffle so the guaranteed characters are not
        // always in the same positions.
        for (var i = length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (characters[i], characters[j]) = (characters[j], characters[i]);
        }

        return new string(characters);
    }

    private static char Pick(string set) =>
        set[RandomNumberGenerator.GetInt32(set.Length)];
}
