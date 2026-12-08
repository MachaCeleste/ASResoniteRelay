using System.Text;
using System.Text.Json;
using FoxCrypto;
using AltStreamLib.Api;
using AltStreamLib.Api.Models.v2;
using AltStreamLib.EventSub;
using AltStreamLib.EventSub.Chat.Models;
using ASResoniteRelay.Models.Application;
using ASResoniteRelay.Modules;
using AltStreamLib.Logging;

namespace ASResoniteRelay;

public class Program
{
    public static ApiClient? _api;
    public static EventSubClient? _client;

    private static UserConfig? _config;
    private static string? _passkey;
    private static Bearer? _bearer;

    private const string _fileName = "UserSettings.dat";

    public static async Task Main()
    {
        new Logger();
        Logger.Singleton.OnLog += (logMessage) =>
        {
            if (logMessage.LogLevel == LogLevel.Ping) return;
            Console.WriteLine($"[{logMessage.LogLevel}] {logMessage.Message}");
        };
        await LoginAsync();
        new SocketHandler();

        while (true)
        {
            string? input = Console.ReadLine();
            if (input == null) continue;

            string[]? x = input.Split(' ');
            switch (x[0])
            {
                case "exit":
                    {
                        _api?.Dispose();
                        _client?.Dispose();
                        SocketHandler.Singleton?.Dispose();
                        Environment.Exit(0);
                        break;
                    }
            }
        }
    }

    private static async Task LoginAsync()
    {
        try
        {
            if (File.Exists(_fileName))
            {
                string data = File.ReadAllText(_fileName);

                string? json = null;
                int max = 3;
                int i = 0;
                do
                {
                    i++;
                    Console.WriteLine($"Attempt {i}/{max}...");
                    Console.WriteLine("Datacrypt Password: ");
                    string? password = ReadPassword();
                    if (string.IsNullOrWhiteSpace(password)) continue;
                    _passkey = Crypto.GetPasskey(password);

                    json = Crypto.Run(data, _passkey, "dec");

                    if (json == null)
                    {
                        Console.WriteLine("Incorrect password.");
                        continue;
                    }
                }
                while (json == null && i <= max);
                if (json == null)
                {
                    Console.WriteLine("Too many failed attempts!");
                    Environment.Exit(1);
                }

                UserConfig? config = JsonSerializer.Deserialize<UserConfig>(json);
                if (config == null)
                {
                    NullReferenceException e = new NullReferenceException("Config corrupted!");
                    throw e;
                }

                _config = config;
            }
            else
            {
                int min = 8;
                Console.WriteLine($"Please enter a strong datacrypt password (min length {min}): ");
                string? dataPass = ReadPassword();
                if (string.IsNullOrWhiteSpace(dataPass) || dataPass.Length < min)
                {
                    Console.WriteLine("Invalid datacrypt password!");
                    Environment.Exit(1);
                }
                _passkey = Crypto.GetPasskey(dataPass);

                Console.WriteLine("Please enter your bot token: ");
                string? token = ReadPassword();
                if (string.IsNullOrEmpty(token) || token.Length < 55)
                {
                    Console.WriteLine("Invalid bot token!");
                    Environment.Exit(1);
                }

                _config = new(token);
            }

            if (_config.CookiesJson == null)
            {
                Console.WriteLine("If you would like to use full auth systems please enter your altstream password: ");
                string? altstreamPass = ReadPassword();
                if (!string.IsNullOrWhiteSpace(altstreamPass))
                {
                    _api = new(_config.BotToken);
                    _bearer = await _api.GetTokenBearerAsync(_config.BotToken);
                    if (_bearer == null)
                    {
                        Console.WriteLine("Failed to get bearer info!");
                        Environment.Exit(1);
                    }

                    var cookieJson = await _api.AuthenticateAsync(_bearer.Channel, altstreamPass);
                    altstreamPass = null;

                    if (cookieJson == null)
                    {
                        Console.WriteLine("Failed to login!");
                        Environment.Exit(1);
                    }

                    _config.CookiesJson = cookieJson;
                }
            }

            await SaveConfigAsync();

            if (_api == null)
            {
                _api = new(_config.BotToken, _config.CookiesJson);
                _bearer = await _api.GetTokenBearerAsync(_config.BotToken);
            }

            if (_bearer == null)
            {
                var ex = new Exception("Failed to get token bearer info");
                throw ex;
            }

            if (_config.CookiesJson != null)
                await _api.GetSessionAsync();

            Console.Write("Auth Status: ");
            if (_api.Session == null)
                Console.WriteLine("Token");
            else
                Console.WriteLine("Full");
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            throw;
        }

        _client = new(_bearer.Channel, _config.BotToken);
        SubEvents();
        _ = _client.ConnectAsync();
    }

    private static void SubEvents()
    {
        if (_client == null) return;

        _client.OnConnected += () =>
        Console.WriteLine($"{nameof(_client)} connected");

        _client.OnMessageReceived += OnEventReceived;
        _client.OnReplyReceived += OnEventReceived;

        _client.OnHighlightReceived += OnEventReceived;
        _client.OnRedemptionReceived += OnEventReceived;

        _client.OnFollowReceived += OnEventReceived;

        _client.OnSubscriptionReceived += OnEventReceived;
        _client.OnTipReceived += OnEventReceived;
        _client.OnShopReceived += OnEventReceived;

        _client.OnRaidReceived += OnEventReceived;
    }

    private static async Task SaveConfigAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_passkey))
            {
                var ex = new Exception("Passkey is null, how did you manage?");
                throw ex;
            }

            string json = JsonSerializer.Serialize(_config);
            if (json == null)
            {
                var ex = new Exception("Failed to serialize config");
                throw ex;
            }

            string? data = Crypto.Run(json, _passkey);
            if (data == null)
            {
                var ex = new Exception("Encryption failure");
                throw ex;
            }

            File.WriteAllText(_fileName, data);
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error writing config: {e.Message}");
        }
    }

    private static string ReadPassword()
    {
        StringBuilder password = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace && password.Length > 0)
            {
                password.Remove(password.Length - 1, 1);
                Console.Write("\b \b");
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                Console.Write("*");
            }
        }
        Console.WriteLine();
        return password.ToString();
    }
    
    private static void OnEventReceived(Data data)
    {
        string json = JsonSerializer.Serialize(data);
        SocketHandler.Singleton?.SendClientsMessageAsync(json);
    }
}
