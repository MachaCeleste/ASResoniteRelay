namespace ASResoniteRelay.Models.Application;

internal class UserConfig(string botToken, string? cookiesJson = null)
{
    public string BotToken { get; set; } = botToken;
    public string? CookiesJson { get; set; } = cookiesJson;
}
