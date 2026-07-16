using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

// Mesma técnica usada em Knowletter.Auth.Infrastructure — duplicada aqui de propósito, é um
// detalhe de Infrastructure de cada serviço, não algo que devesse virar um pacote compartilhado.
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

public sealed class WishlistIdSerializer : GuidBackedIdSerializer<WishlistId>
{
    public WishlistIdSerializer() : base(WishlistId.From, id => id.Value)
    {
    }
}

public sealed class ItemIdSerializer : GuidBackedIdSerializer<ItemId>
{
    public ItemIdSerializer() : base(ItemId.From, id => id.Value)
    {
    }
}

public sealed class PersonIdSerializer : GuidBackedIdSerializer<PersonId>
{
    public PersonIdSerializer() : base(PersonId.From, id => id.Value)
    {
    }
}

public sealed class UserIdSerializer : GuidBackedIdSerializer<UserId>
{
    public UserIdSerializer() : base(UserId.From, id => id.Value)
    {
    }
}
