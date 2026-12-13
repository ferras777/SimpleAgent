using System.Text.RegularExpressions;

namespace SimpleAgent.Models.Runs;

/// <summary>Identifies a preferred presentation for a desktop answer.</summary>
public enum DesktopTopic
{
    /// <summary>Leave presentation to the requested or inferred answer format.</summary>
    Default,
    /// <summary>Show a forecast or current conditions with the weather presenter.</summary>
    Weather,
    /// <summary>Show a sporting event or explanation with the athlete.</summary>
    Sports,
    /// <summary>Show game recommendations or rules with the gamer.</summary>
    Games,
    /// <summary>Show a dated digest with sources.</summary>
    News,
    /// <summary>Show a New Year greeting or celebration idea.</summary>
    NewYear,
    /// <summary>Show a Christmas greeting or tradition.</summary>
    Christmas,
    /// <summary>Show a numbered reference list without checkboxes.</summary>
    List,
    /// <summary>Show one or more physical locations.</summary>
    Address,
    /// <summary>Show opening times, closures and exceptions for a specific place.</summary>
    Hours,
    /// <summary>Show a recipe with ingredients and preparation steps.</summary>
    Recipe,
    /// <summary>Show a short procedure in order.</summary>
    Steps
}

/// <summary>Shares desktop presentation hints between the model request and the local renderer.</summary>
public static class DesktopTopics
{
    /// <summary>Finds explicit topic cues without overriding a request for plain text or code.</summary>
    /// <param name="question">The user's original message, without tool output or attachments.</param>
    public static DesktopTopic Detect(string question)
    {
        if (_explicitFormat.IsMatch(question))
        {
            return DesktopTopic.Default;
        }

        if (_weather.IsMatch(question))
        {
            return DesktopTopic.Weather;
        }

        if (_news.IsMatch(question))
        {
            return DesktopTopic.News;
        }

        if (_sports.IsMatch(question))
        {
            return DesktopTopic.Sports;
        }

        if (_hours.IsMatch(question))
        {
            return DesktopTopic.Hours;
        }

        if (_address.IsMatch(question) && !_digitalAddress.IsMatch(question))
        {
            return DesktopTopic.Address;
        }

        if (_recipe.IsMatch(question))
        {
            return DesktopTopic.Recipe;
        }

        if (_newYear.IsMatch(question))
        {
            return DesktopTopic.NewYear;
        }

        if (_christmas.IsMatch(question))
        {
            return DesktopTopic.Christmas;
        }

        if (_games.IsMatch(question))
        {
            return DesktopTopic.Games;
        }

        if (_steps.IsMatch(question))
        {
            return DesktopTopic.Steps;
        }

        if (_list.IsMatch(question) && !_checklist.IsMatch(question))
        {
            return DesktopTopic.List;
        }

        return DesktopTopic.Default;
    }

    /// <summary>Returns the lowercase fence name used in both model instructions and desktop rendering.</summary>
    /// <param name="topic">The preferred desktop presentation.</param>
    public static string WidgetTag(this DesktopTopic topic) => topic.ToString().ToLowerInvariant();

    private static readonly Regex _news = new(
        @"\b(?:news|headlines|current affairs|новост(?:ь|и|ей|ям|ями|ях|н\w*)|" +
        @"что (?:нового|произошло) в мире)\b", OPTIONS);
    private static readonly Regex _newYear = new(
        @"\b(?:new year(?:['’]s)?|нов(?:ый|ым|ого|ому|ом) год(?:а|ом|у)?|новогодн\w*)\b", OPTIONS);
    private static readonly Regex _christmas = new(
        @"\b(?:christmas|xmas|рождеств\w*)\b", OPTIONS);
    private static readonly Regex _checklist = new(
        @"\b(?:checklist|to[ -]?do|shopping|packing|grocer(?:y|ies)|чек[ -]?лист\w*|дел|задач|покупок|" +
        @"продуктов|вещей|взять с собой)\b", OPTIONS);
    private static readonly Regex _list = new(
        @"\b(?:list(?:s| of)?|shortlist|спис(?:ок|к[аиуе]|ком)|перечисли\w*|подборк[аиу])\b", OPTIONS);
    private static readonly Regex _digitalAddress = new(
        @"\b(?:ip(?:v[46])?|mac|e-?mail|web|url|электронн\w* почт\w*|адрес (?:сайта|страницы|почты))\b", OPTIONS);
    private static readonly Regex _address = new(
        @"\b(?:address(?:es)?|where (?:is|are) .+ located|how (?:do i|to) get to|" +
        @"адрес(?:а|ов|у|ом|е)?|где наход(?:ится|ятся)|как (?:добраться|проехать|пройти) до)\b", OPTIONS);
    private static readonly Regex _hours = new(
        @"\b(?:(?:opening|business|working|store|office|holiday) hours|" +
        @"(?:when|what time) (?:does|do) .+ (?:open|close)|" +
        @"(?:is|are) .+ open|open (?:now|today|tomorrow)|часы работы|(?:график|режим|время) работы|" +
        @"(?:до|со) скольки|когда работ\w*|работает ли|открыт[аоы]? ли|" +
        @"открывается|закрывается|во сколько (?:откр|закр)\w*)\b", OPTIONS);
    private static readonly Regex _recipe = new(
        @"\b(?:recipes?|how (?:to|do i) (?:cook|bake)|what (?:can i|to) cook|рецепт(?:ы|а|у|ом|ов)?|" +
        @"(?:что|как) (?:можно )?(?:приготовить|готовить|испечь|сварить|запечь|пожарить))\b", OPTIONS);
    private static readonly Regex _steps = new(
        @"\b(?:step[ -]by[ -]step|instructions for|how (?:to|do i) (?:clean|remove|wash|fold|organize|fix)|" +
        @"пошагов\w*|по шагам|инструкци[яию]|" +
        @"как (?:очистить|отмыть|удалить|сложить|собрать|починить|постирать))\b", OPTIONS);
    private static readonly Regex _games = new(
        @"\b(?:games?|gaming|video ?games?|gameplay|board ?games?|chess|игр(?:[аыуе]|ой|ах|ами)?|" +
        @"играть|поиграть|поиграем|видеоигр\w*|настолк\w*|геймпле\w*|шахмат\w*)\b", OPTIONS);

    private const RegexOptions OPTIONS = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        | RegexOptions.NonBacktracking;
    private static readonly Regex _explicitFormat = new(
        @"\b(?:json|yaml|xml|csv|plain text|text only|number only|no widgets?|без (?:виджет(?:а|ов)|карточ(?:ки|ек))|" +
        @"(?:просто|только|обычным) текстом|только (?:число|цифр\w*|код))\b", OPTIONS);
    private static readonly Regex _weather = new(
        @"\b(?:weather|rain(?:ing)?|snow(?:ing)?|forecast for (?:today|tomorrow|this weekend)|" +
        @"погод(?:[аеыу]|ой|к[аеу]|н\p{IsCyrillic}*)|метеопрогноз\w*|" +
        @"дожд[ьяеиёмю]+|снег[ауе]?|градусов (?:сейчас |завтра |сегодня )?в|прогноз (?:в |на )?(?:сегодня|завтра|" +
        @"выходные|неделю))\b", OPTIONS);
    private static readonly Regex _sports = new(
        @"\b(?:sports?|football|soccer|tennis|hockey|basketball|volleyball|baseball|rugby|cricket|boxing|olympics|" +
        @"olympic games|" +
        @"backyard[ -]?ultra|ultra(?:marathon|trail)|marathon|triathlon|trail running|formula 1|" +
        @"nba|nhl|fifa|uefa|нхл|нба|фифа|уефа|(?:спорт|футбол|теннис|хокке|баскетбол|волейбол|биатлон|офсайд|" +
        @"олимпиад|олимпийск|чемпионат|матч|турнир|забег|триатлон|ультрамарафон|марафон)\p{IsCyrillic}*)\b", OPTIONS);
}
