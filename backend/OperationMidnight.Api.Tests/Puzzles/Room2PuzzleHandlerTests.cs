using System.Text.Json;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>
/// Хендлер Кімнати 2 (ActionContract.md §5): ролі, пакування замовлень
/// конвеєра, капсула пневмопошти, код від гаража, перехід у Кімнату 3.
/// Тексти фідбеку — символьно з таблиць контракту; назви дій — рядкові
/// літерали (як в <c>ActionTypesTests</c> — незалежність від реєстру).
/// Файл розділено на частини за областями загадок (AGENTS.md, компакність):
/// <c>.Capsule</c>, <c>.Garage</c>, <c>.Roles</c>.
/// </summary>
public partial class Room2PuzzleHandlerTests
{
    private const string Pack = "R2_PACK_GIFT";
    private const string Send = "R2_SEND_TUBE";
    private const string Open = "R2_OPEN_PACKAGE";
    private const string Unlock = "R2_UNLOCK_GARAGE";

    private const string RoleError = "Ця дія недоступна для вашої ролі.";
    private const string InvalidData = "Некоректні дані дії.";
    private const string UnknownAction = "Невідома дія.";
    private const string WrongRoomAction = "Ця дія зараз недоступна.";

    /// <summary>Нотатка капсули з кодом гаража кімнати (§6).</summary>
    private static string CapsuleNote(string code) => $"Перфокарта з капсули: код від гаража {code}";

    private static readonly Room2PuzzleHandler Handler = new();

    private static GameRoom NewRoom() => new()
    {
        RoomCode = "TEST",
        Room2 = GameRules.CreateRoom2State(),
    };

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement;

    private static PuzzleResult Act(GameRoom room, string actionType, PlayerRole role, string payloadJson = "{}") =>
        Handler.Handle(room, role, actionType, Json(payloadJson));

    private static GameRoom RoomWithAllGiftsPacked()
    {
        var room = NewRoom();
        foreach (var order in GameRules.GiftOrders)
        {
            Act(room, Pack, PlayerRole.Player1,
                $"{{\"ribbonColor\":\"{order.RibbonColor}\",\"stickerType\":\"{order.StickerType}\"}}");
        }

        return room;
    }

    // --- Пакування (R2_PACK_GIFT, P1) ---

    [Fact]
    public void PackGift_AllThreeOrdersInSequence_Success()
    {
        var room = NewRoom();
        var expected = new (string Name, string Ribbon, string Sticker)[]
        {
            ("Марта", "Green", "Star"),
            ("Максим", "Gold", "Star"),
            ("Тарас", "Red", "Tree"),
        };

        for (var i = 0; i < expected.Length; i++)
        {
            var (name, ribbon, sticker) = expected[i];
            var result = Act(room, Pack, PlayerRole.Player1,
                $"{{\"ribbonColor\":\"{ribbon}\",\"stickerType\":\"{sticker}\"}}");

            Assert.True(result.Caller.Success);
            Assert.Equal("success", result.Caller.Sound);
            Assert.Equal($"Подарунок для {name} запаковано ({i + 1}/3).", result.Caller.Message);
            Assert.Equal(i + 1, room.Room2.PackedGiftsCount);
        }
    }

    [Theory]
    [InlineData("{\"ribbonColor\":\"Gold\",\"stickerType\":\"Snowflake\"}")] // хибний бант
    [InlineData("{\"ribbonColor\":\"Red\",\"stickerType\":\"Star\"}")] // хибна наліпка
    [InlineData("{\"ribbonColor\":\"Gold\",\"stickerType\":\"Tree\"}")] // переплутані: бант Максима + наліпка Тараса
    public void PackGift_Mismatch_StateUnchangedWithError(string payloadJson)
    {
        var room = NewRoom();

        var result = Act(room, Pack, PlayerRole.Player1, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal("Брак пакування! Перевірте вимоги в листі дитини.", result.Caller.Message);
        Assert.Equal("error", result.Caller.Sound);
        Assert.Equal(0, room.Room2.PackedGiftsCount);
    }

    [Theory]
    [InlineData("{\"ribbonColor\":\"Purple\",\"stickerType\":\"Snowflake\"}")]
    [InlineData("{\"ribbonColor\":\"red\",\"stickerType\":\"Snowflake\"}")]
    [InlineData("{\"ribbonColor\":\"Red\",\"stickerType\":\"Flake\"}")]
    [InlineData("{\"ribbonColor\":\"Red\",\"stickerType\":\"snowflake\"}")]
    [InlineData("{\"ribbonColor\":3,\"stickerType\":\"Snowflake\"}")]
    [InlineData("{\"ribbonColor\":\"Red\",\"stickerType\":true}")]
    [InlineData("{\"ribbonColor\":null,\"stickerType\":\"Snowflake\"}")]
    [InlineData("{\"stickerType\":\"Snowflake\"}")]
    [InlineData("{\"ribbonColor\":\"Red\"}")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("\"Red\"")]
    [InlineData("null")]
    public void PackGift_InvalidPayload_ReturnsInvalidData(string payloadJson)
    {
        var room = NewRoom();

        var result = Act(room, Pack, PlayerRole.Player1, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal(0, room.Room2.PackedGiftsCount);
    }

    [Fact]
    public void PackGift_FourthAttempt_AfterAllPacked_InfoWithoutChanges()
    {
        var room = RoomWithAllGiftsPacked();

        var fourth = Act(room, Pack, PlayerRole.Player1,
            "{\"ribbonColor\":\"Red\",\"stickerType\":\"Snowflake\"}");

        Assert.True(fourth.Caller.Success);
        Assert.Equal("Усі подарунки вже запаковано.", fourth.Caller.Message);
        Assert.Null(fourth.Caller.Sound);
        Assert.Equal(3, room.Room2.PackedGiftsCount);
    }

    [Fact]
    public void PackGift_FourthAttemptMismatch_InfoPrecedesMatch()
    {
        // Інфо-гілка передує порівнянню: навіть хибна комбінація при
        // count == 3 повертає інфо, а не «Брак пакування…».
        var room = RoomWithAllGiftsPacked();

        var fourth = Act(room, Pack, PlayerRole.Player1,
            "{\"ribbonColor\":\"Gold\",\"stickerType\":\"Star\"}");

        Assert.True(fourth.Caller.Success);
        Assert.Equal("Усі подарунки вже запаковано.", fourth.Caller.Message);
        Assert.Equal(3, room.Room2.PackedGiftsCount);
    }
}
