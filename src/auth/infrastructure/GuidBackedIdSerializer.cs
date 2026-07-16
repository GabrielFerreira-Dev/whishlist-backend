using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

// Ensina o MongoDB.Driver a (de)serializar um Id forte (ex.: UserId) como se fosse um Guid puro —
// o Domain nunca precisa saber disso; é só a Infrastructure "traduzindo" para o formato de persistência.
public abstract class GuidBackedIdSerializer<TId> : SerializerBase<TId>
{
    private readonly Func<Guid, TId> _fromGuid;
    private readonly Func<TId, Guid> _toGuid;

    protected GuidBackedIdSerializer(Func<Guid, TId> fromGuid, Func<TId, Guid> toGuid)
    {
        _fromGuid = fromGuid;
        _toGuid = toGuid;
    }

    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, TId value)
    {
        context.Writer.WriteBinaryData(new BsonBinaryData(_toGuid(value), GuidRepresentation.Standard));
    }

    public override TId Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var binaryData = context.Reader.ReadBinaryData();
        return _fromGuid(binaryData.ToGuid());
    }
}

public sealed class UserIdSerializer : GuidBackedIdSerializer<UserId>
{
    public UserIdSerializer() : base(UserId.From, id => id.Value)
    {
    }
}
