using System.Reflection;
using Meitou.Localisation;
using Meitou.Modding;

namespace MerchantSkill.Tests;

public class MerchantSkillTextTests
{
    [Fact]
    public void EnglishAndSpanishCoverTheSameSourceTexts()
    {
        Assert.Equal(
            MerchantSkillText.English.Keys.Order(StringComparer.Ordinal),
            MerchantSkillText.Spanish.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void CataloguesCoverEveryPlayerFacingText()
    {
        var english = ReadCatalogue("en_GB");
        var spanish = ReadCatalogue("es_ES");

        foreach (string source in PlayerFacingTexts())
        {
            Assert.True(MerchantSkillText.English.ContainsKey(source), source);
            Assert.True(MerchantSkillText.Spanish.ContainsKey(source), source);
            Assert.Equal(MerchantSkillText.English[source], english.Find(source));
            Assert.Equal(MerchantSkillText.Spanish[source], spanish.Find(source));
        }
    }

    [Fact]
    public void EnglishKeepsTheSourceText()
    {
        foreach (var (source, shown) in MerchantSkillText.English)
            Assert.Equal(source, shown);
    }

    [Fact]
    public void PlaceholdersMatchInEveryLanguage()
    {
        foreach (string source in MerchantSkillText.English.Keys)
        {
            Assert.Equal(Placeholders(source), Placeholders(MerchantSkillText.English[source]));
            Assert.Equal(Placeholders(source), Placeholders(MerchantSkillText.Spanish[source]));
        }
    }

    static IEnumerable<string> PlayerFacingTexts()
    {
        foreach (string source in MerchantSkillText.English.Keys)
            yield return source;

        foreach (var property in typeof(MerchantSkillSettings).GetProperties())
        {
            if (property.GetCustomAttribute<SettingAttribute>() is not { } setting) continue;
            yield return setting.Label;
            if (setting.Hint.Length > 0) yield return setting.Hint;
        }
    }

    static GettextCatalog ReadCatalogue(string language)
    {
        string path = Path.Combine(RepoRoot(), "src", "MerchantSkill", "locale", language, "LC_MESSAGES", MerchantSkillText.Domain + ".po");
        Assert.True(File.Exists(path), path);
        return GettextCatalog.ReadPo(File.ReadAllText(path));
    }

    static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "MerchantSkillKenshi.sln")))
                return dir.FullName;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("MerchantSkillKenshi.sln");
    }

    static string[] Placeholders(string text) =>
        [.. System.Text.RegularExpressions.Regex.Matches(text, @"\{\d+\}").Select(match => match.Value)];
}
