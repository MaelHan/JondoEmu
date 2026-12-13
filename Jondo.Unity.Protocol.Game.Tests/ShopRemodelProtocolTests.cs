using Google.Protobuf;
using Jondo.Unity.Protocol.Game.Wire;
using Xunit;

namespace Jondo.Unity.Protocol.Game.Tests;

public sealed class ShopRemodelProtocolTests
{
    private static readonly GameCodec Codec = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-42)]
    public void Native_selection_remodel_uses_outer_int64_id_and_indexed_colors(int uid)
    {
        const long id = 9_100_000_123;
        int[] colors = [0x01112233, 0x02445566, 0x03778899];
        byte[] palette = Write(writer => { foreach (int color in colors) writer.WriteInt32(color); });
        byte[] model = [.. Text(1, "Remodeled"), .. Var(2, 221), .. Msg(3, palette),
            .. Var(5, 28), .. Var(6, 1), .. Var(7, 8)];
        // kvj.f1 = lpg whose f3 is lpj. Native lpg.f2 stays zero; kvj.f2 owns the id.
        byte[] payload = [.. Msg(1, Msg(3, model)), .. Var(2, id)];
        var frame = Codec.Decode(CodecTests.Frame(2, "kvj", payload, uid));
        var request = Assert.IsType<CharacterSelectionWithRemodelRequest>(frame.Content);
        Assert.Equal(uid, frame.Uid);
        Assert.Equal(id, request.CharacterId);
        Assert.Equal(0, request.Character.Id);
        var body = Assert.IsType<CharacterComplementCaseCharacterRemodelingInformation>(request.Character.ComplementCase).Value;
        Assert.Equal(("Remodeled", 221, 28, Gender.Female, 8), (body.Name, body.Head, body.BodyId, body.Gender, body.BreedId));
        Assert.Equal(colors, body.Colors);
        Assert.Null(body.CharacterToRemodelInformation);
        var encoded = Codec.ReadEnvelope(Codec.Encode(frame));
        Assert.Equal(GameMessageKind.Request, encoded.Kind);
        Assert.Equal("kvj", encoded.Alias);
        Assert.Equal(uid, encoded.Uid);
        Assert.Equal(payload, encoded.Content.Value.ToByteArray());
        Assert.Throws<GameConversionException>(() => Codec.Decode(CodecTests.Frame(1, "kvj", payload)));
    }

    [Fact]
    public void Selection_remodel_requires_a_character_payload()
        => Assert.Throws<GameConversionException>(() => Codec.Decode(CodecTests.Frame(2, "kvj", Var(2, 91))));

    private static byte[] Var(int field, long value) => Write(writer => { writer.WriteTag(field, WireFormat.WireType.Varint); writer.WriteInt64(value); });
    private static byte[] Text(int field, string value) => Msg(field, System.Text.Encoding.UTF8.GetBytes(value));
    private static byte[] Msg(int field, byte[] value) => Write(writer => { writer.WriteTag(field, WireFormat.WireType.LengthDelimited); writer.WriteBytes(ByteString.CopyFrom(value)); });
    private static byte[] Write(Action<CodedOutputStream> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new CodedOutputStream(stream, leaveOpen: true)) write(writer);
        return stream.ToArray();
    }
}
