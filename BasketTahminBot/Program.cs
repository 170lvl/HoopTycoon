using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

// --- HoopTycoon İmparatorluk Merkezi ---
var botClient = new TelegramBotClient("8207126611:AAGK8Gn4RT2ojQJRnDkGrJVvy7GpngfaVIE");
var players = new Dictionary<long, Player>();

Console.WriteLine("🏀 HoopTycoon Sistemi Başlatıldı. Oyuncular bekleniyor...");

botClient.StartReceiving(HandleUpdateAsync, (c, ex, t) => Task.CompletedTask);

async Task HandleUpdateAsync(ITelegramBotClient client, Update update, CancellationToken ct)
{
    if (update.Message is not { Text: { } msgText } message) return;
    long id = message.Chat.Id;

    // 1. Kayıt ve Referans Sistemi
    if (!players.ContainsKey(id))
    {
        players[id] = new Player { Name = message.Chat.FirstName ?? "Oyuncu" };
        if (msgText.Contains(" "))
        {
            string refIdStr = msgText.Split(' ')[1];
            if (long.TryParse(refIdStr, out long refId) && players.ContainsKey(refId))
            {
                players[id].InvitedBy = refId;
                players[refId].Balance += 10000; // Davet edene dürüst bonus
                await client.SendMessage(refId, "🎊 Referansınla yeni bir oyuncu geldi! +10,000 $BASKET kazandın.");
            }
        }
    }

    var p = players[id];

    // 2. Ana Menü
    if (msgText.StartsWith("/start"))
    {
        var menu = new InlineKeyboardMarkup(new[] {
            new [] { InlineKeyboardButton.WithWebApp("🏀 OYUNA GİR (SAHA)", new WebAppInfo { Url = "https://senin-vercel-linkin.com" }) },
            new [] { InlineKeyboardButton.WithCallbackData("🪙 COINFLIP (1.000)", "game_flip"), InlineKeyboardButton.WithCallbackData("💰 ÇEKİM", "withdraw") },
            new [] { InlineKeyboardButton.WithCallbackData("👥 DAVET LİNKİ", "get_ref") }
        });

        await client.SendMessage(id, $"🏀 **HoopTycoon Dashboard**\n\n💰 Bakiye: {p.Balance} $BASKET\n👥 Referans Sayın: {players.Values.Count(x => x.InvitedBy == id)}", parseMode: ParseMode.Markdown, replyMarkup: menu);
    }
}

// Oyuncu ve Sistem Modeli
public class Player
{
    public string Name { get; set; } = "";
    public long Balance { get; set; } = 1000;
    public long? InvitedBy { get; set; }
}
Console.ReadLine();