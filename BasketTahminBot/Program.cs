using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

// --- HoopTycoon Core Engine ---
var botClient = new TelegramBotClient("8207126611:AAGK8Gn4RT2ojQJRnDkGrJVvy7GpngfaVIE");
var userDb = new Dictionary<long, PlayerStats>(); // Basit veritabanı

Console.WriteLine("🏀 HoopTycoon Backend Yayında! Oyuncular bekleniyor...");

botClient.StartReceiving(HandleUpdate, (c, ex, t) => Task.CompletedTask);

async Task HandleUpdate(ITelegramBotClient client, Update update, CancellationToken ct)
{
    if (update.Message is not { Text: { } msgText } message) return;
    long id = message.Chat.Id;

    if (!userDb.ContainsKey(id)) userDb[id] = new PlayerStats { Balance = 1000 };
    var player = userDb[id];

    if (msgText == "/start")
    {
        var menu = new InlineKeyboardMarkup(new[] {
            new [] { InlineKeyboardButton.WithWebApp("🏀 SAHAYA ÇIK (OYNA)", new WebAppInfo { Url = "https://hooptycoon-game.vercel.app" }) },
            new [] { InlineKeyboardButton.WithCallbackData("🪙 COINFLIP (500 $BASKET)", "flip_500") },
            new [] { InlineKeyboardButton.WithCallbackData("🏆 SIRALAMA", "leaderboard") }
        });

        await client.SendMessage(id,
            $"🏀 **HoopTycoon İmparatorluğuna Hoş Geldin!**\n\n💰 **Bakiyen:** {player.Balance} $BASKET\n⚡ **Enerji:** 100/100\n\nEkrana dokunarak puan kazan, kazandığın puanlarla Coinflip at ve paraya çevir!",
            parseMode: Telegram.Bot.Types.Enums.ParseMode.Markdown, replyMarkup: menu);
    }
}

// Oyuncu Veri Yapısı
public class PlayerStats { public long Balance { get; set; } }
Console.ReadLine();