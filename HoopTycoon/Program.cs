using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using Telegram.Bot.Types;

// Minimal ASP.NET Core app that also runs a Telegram bot as a hosted service.
var builder = WebApplication.CreateBuilder(args);

// NOTE: move token to environment variable or secret store in production
var botToken = Environment.GetEnvironmentVariable("HOOP_BOT_TOKEN") ?? "8207126611:AAGK8Gn4RT2ojQJRnDkGrJVvy7GpngfaVIE";

// Services
builder.Services.AddSingleton<ITelegramBotClient>(_ => new TelegramBotClient(botToken));
builder.Services.AddSingleton(new ConcurrentDictionary<long, Player>());
builder.Services.AddHostedService<TelegramBotService>();

var app = builder.Build();

// Serve static files from wwwroot (index.html)
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Text("OK"));

app.Lifetime.ApplicationStarted.Register(() => Console.WriteLine("HoopTycoon web + bot started."));

await app.RunAsync();

// Hosted service that runs the Telegram long-polling receiver
public class TelegramBotService : BackgroundService
{
    private readonly ITelegramBotClient _botClient;
    private readonly ConcurrentDictionary<long, Player> _players;

    public TelegramBotService(ITelegramBotClient botClient, ConcurrentDictionary<long, Player> players)
    {
        _botClient = botClient;
        _players = players;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _botClient.StartReceiving(HandleUpdateAsync, PollingErrorHandler, cancellationToken: stoppingToken);
        return Task.CompletedTask; // StartReceiving runs in background
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _botClient.StopReceivingAsync(cancellationToken: cancellationToken);
        await base.StopAsync(cancellationToken);
    }

    private Task PollingErrorHandler(ITelegramBotClient client, Exception exception, CancellationToken ct)
    {
        Console.WriteLine($"Polling error: {exception.GetType()}: {exception.Message}");
        return Task.CompletedTask;
    }

    private async Task HandleUpdateAsync(ITelegramBotClient client, Update update, CancellationToken ct)
    {
        try
        {
            if (update?.Message == null) return;
            var message = update.Message;
            var chatId = message.Chat.Id;

            // Ensure player exists
            var player = _players.GetOrAdd(chatId, id => new Player { Name = message.Chat.FirstName ?? "Oyuncu" });

            // Handle Web App data (Telegram WebApp.sendData -> message.WebAppData.Data)
            if (message.WebAppData != null && !string.IsNullOrEmpty(message.WebAppData.Data))
            {
                try
                {
                    using var doc = JsonDocument.Parse(message.WebAppData.Data);
                    var root = doc.RootElement;
                    int earned = 0;
                    if (root.TryGetProperty("score", out var scoreEl) && scoreEl.ValueKind == JsonValueKind.Number)
                        earned = scoreEl.GetInt32();
                    else if (root.TryGetProperty("earned", out var eEl) && eEl.ValueKind == JsonValueKind.Number)
                        earned = eEl.GetInt32();

                    if (earned > 0)
                    {
                        player.Balance += earned;
                        await client.SendTextMessageAsync(chatId, $"🎉 Puan alındı: +{earned} $BASKET. Yeni bakiye: {player.Balance} $BASKET");
                    }
                    else
                    {
                        await client.SendTextMessageAsync(chatId, "Veri alındı ancak geçerli puan bulunamadı.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"WebAppData parse error: {ex.Message}");
                    await client.SendTextMessageAsync(chatId, "Gönderilen veriyi işlerken hata oluştu.");
                }

                return;
            }

            var text = message.Text ?? string.Empty;

            // Registration with referral: user can send "/start <refId>"
            if (text.StartsWith("/start"))
            {
                var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 1 && long.TryParse(parts[1], out var refId))
                {
                    if (_players.TryGetValue(refId, out var refPlayer) && player.InvitedBy == null && refId != chatId)
                    {
                        player.InvitedBy = refId;
                        refPlayer.Balance += 10000;
                        await client.SendTextMessageAsync(refId, "🎊 Referansınla yeni bir oyuncu geldi! +10,000 $BASKET kazandın.");
                    }
                }

                var menu = new InlineKeyboardMarkup(new[] {
                    new [] { InlineKeyboardButton.WithWebApp("🏀 OYUNA GİR (SAHA)", new WebAppInfo { Url = "/index.html" }) },
                    new [] { InlineKeyboardButton.WithCallbackData("🪙 COINFLIP (1.000)", "game_flip"), InlineKeyboardButton.WithCallbackData("💰 ÇEKİM", "withdraw") },
                    new [] { InlineKeyboardButton.WithCallbackData("👥 DAVET LİNKİ", "get_ref") }
                });

                await client.SendTextMessageAsync(chatId, $"🏀 **HoopTycoon Dashboard**\n\n💰 Bakiye: {player.Balance} $BASKET\n👥 Referans Sayın: {_players.Values.Count(x => x.InvitedBy == chatId)}",
                    parseMode: ParseMode.Markdown, replyMarkup: menu);
            }

            // Additional callback handling can be added here (coinflip, withdraw, get_ref)
        }
        catch (Exception ex)
        {
            Console.WriteLine($"HandleUpdate error: {ex.Message}");
        }
    }
}

public class Player
{
    public string Name { get; set; } = string.Empty;
    public long Balance { get; set; } = 1000;
    public long? InvitedBy { get; set; }
}
