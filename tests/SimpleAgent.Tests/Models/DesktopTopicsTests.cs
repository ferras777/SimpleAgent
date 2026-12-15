using SimpleAgent.Models.Runs;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Models")]
public sealed class DesktopTopicsTests
{
    [Theory]
    [InlineData("Погода и новости спорта", DesktopTopic.Weather)]
    [InlineData("HEADLINES about football", DesktopTopic.News)]
    [InlineData("Список олимпийских игр", DesktopTopic.Sports)]
    [InlineData("Адрес и часы работы музея", DesktopTopic.Hours)]
    [InlineData("How do I get to the games?", DesktopTopic.Address)]
    [InlineData("Рецепты на Новый год", DesktopTopic.Recipe)]
    [InlineData("Christmas and New Year’s Eve", DesktopTopic.NewYear)]
    [InlineData("Список рождественских игр", DesktopTopic.Christmas)]
    [InlineData("Chess instructions for beginners", DesktopTopic.Games)]
    [InlineData("Пошаговая инструкция и список", DesktopTopic.Steps)]
    [InlineData("Перечисли столицы", DesktopTopic.List)]
    [InlineData("Отзывы о погоде, только текстом", DesktopTopic.Default)]
    [InlineData("When does the library open? JSON", DesktopTopic.Default)]
    [InlineData("Where is this IPv6 address located?", DesktopTopic.Default)]
    [InlineData("Список адресов электронной почты", DesktopTopic.List)]
    [InlineData("Shopping list", DesktopTopic.Default)]
    [InlineData("Список задач", DesktopTopic.Default)]
    [InlineData("newspaper weather_report непогода", DesktopTopic.Default)]
    [InlineData("", DesktopTopic.Default)]
    public void PreservesPriorityAndExclusions(string question, DesktopTopic expected)
    {
        Assert.Equal(expected, DesktopTopics.Detect(question));
    }

    [Theory]
    [InlineData("Is X open?", DesktopTopic.Hours)]
    [InlineData("Are the shops OPEN?", DesktopTopic.Hours)]
    [InlineData("What time do cafés close?", DesktopTopic.Hours)]
    [InlineData("When does A\rB open?", DesktopTopic.Hours)]
    [InlineData("Where are the shops located?", DesktopTopic.Address)]
    [InlineData("Where is X located? Is X open?", DesktopTopic.Hours)]
    [InlineData("Where is X\n located?", DesktopTopic.Default)]
    [InlineData("When does X\r\n close?", DesktopTopic.Default)]
    [InlineData("Is A\n open? Where is B located?", DesktopTopic.Address)]
    [InlineData("Is  open?", DesktopTopic.Default)]
    [InlineData("Where is  located?", DesktopTopic.Default)]
    [InlineData("When do  open?", DesktopTopic.Default)]
    [InlineData("Is X close?", DesktopTopic.Default)]
    [InlineData("Is X opening? Where is X locatedness?", DesktopTopic.Default)]
    [InlineData("This X open? Somewhere is X located?", DesktopTopic.Default)]
    public void RequiresAPlaceAndWholeWordsOnTheSameLine(string question, DesktopTopic expected)
    {
        Assert.Equal(expected, DesktopTopics.Detect(question));
    }

    [Fact]
    public void ChecksTheEntireMessageEvenWithRepeatedPlacePrefixes()
    {
        string prefixes = string.Concat(Enumerable.Repeat("Where is X when does Y ", 10_000));

        Assert.Equal(DesktopTopic.Default, DesktopTopics.Detect(prefixes));
        Assert.Equal(DesktopTopic.Address, DesktopTopics.Detect(prefixes + "Z located?"));
        Assert.Equal(DesktopTopic.Hours, DesktopTopics.Detect(prefixes + "Z close?"));
        Assert.Equal(DesktopTopic.Default, DesktopTopics.Detect(prefixes + "Z close? Без карточек"));
    }
}
