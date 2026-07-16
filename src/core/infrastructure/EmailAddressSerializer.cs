using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

public sealed class EmailAddressSerializer : SerializerBase<EmailAddress>
{
    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, EmailAddress value)
    {
        context.Writer.WriteString(value.Value);
    }

    public override EmailAddress Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        return EmailAddress.Create(context.Reader.ReadString());
    }
}
