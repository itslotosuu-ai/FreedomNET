using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FreedomNET;

public static class DomainListStore
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FreedomNET");
    public static string FilePath => Path.Combine(Folder, "general.list");

    private static readonly string[] Defaults =
    [
        "youtube.com",
        "discord.com",
        "instagram.com",
        "telegram.org"
    ];

    public static List<string> Load()
    {
        Directory.CreateDirectory(Folder);
        if (!File.Exists(FilePath))
            File.WriteAllLines(FilePath, Defaults, Encoding.UTF8);

        return File.ReadAllLines(FilePath, Encoding.UTF8)
            .Select(Normalize)
            .Where(IsValid)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static void Save(IEnumerable<string> domains)
    {
        var clean = domains.Select(Normalize).Where(IsValid)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase);
        Directory.CreateDirectory(Folder);
        File.WriteAllLines(FilePath, clean, new UTF8Encoding(false));
    }

    public static bool IsValid(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain) || domain.Length > 253)
            return false;
        return Regex.IsMatch(domain,
            @"^(?=.{1,253}$)(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?\.)+[a-zA-Z]{2,63}$");
    }

    private static string Normalize(string value) =>
        value.Trim().TrimEnd('.').ToLowerInvariant();
}
