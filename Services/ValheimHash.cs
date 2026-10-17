namespace ValheimCharacterApp.Services;

/// <summary>
/// Implements Valheim's stable string hashing algorithm (djb2 variant).
/// Matches StringExtensionMethods.GetStableHashCode in assembly_utils.dll.
/// </summary>
public static class ValheimHash
{
    public static int GetStableHashCode(string str)
    {
        if (string.IsNullOrEmpty(str)) return 0;

        int num = 5381;
        int num2 = num;

        for (int i = 0; i < str.Length && str[i] != '\0'; i += 2)
        {
            num = ((num << 5) + num) ^ str[i];
            if (i == str.Length - 1 || str[i + 1] == '\0') break;
            num2 = ((num2 << 5) + num2) ^ str[i + 1];
        }

        return num + num2 * 1566083941;
    }
}
