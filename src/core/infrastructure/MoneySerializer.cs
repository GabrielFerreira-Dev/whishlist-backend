using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

// Money vira um sub-documento { amount, currency } — o Domain não sabe (nem precisa saber) disso.
public sealed class MoneySerializer : SerializerBase<Money>
{
    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, Money value)
    {
        var writer = context.Writer;
        writer.WriteStartDocument();
        writer.WriteName("amount");
        writer.WriteDecimal128(new Decimal128(value.Amount));
        writer.WriteName("currency");
        writer.WriteString(value.Currency);
        writer.WriteEndDocument();
    }

    public override Money Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var reader = context.Reader;
        decimal amount = 0m;
        string currency = "BRL";

        reader.ReadStartDocument();
        while (reader.ReadBsonType() != BsonType.EndOfDocument)
        {
            var name = reader.ReadName(Utf8NameDecoder.Instance);
            switch (name)
            {
                case "amount":
                    amount = Decimal128.ToDecimal(reader.ReadDecimal128());
                    break;
                case "currency":
                    currency = reader.ReadString();
                    break;
                default:
                    reader.SkipValue();
                    break;
            }
        }
        reader.ReadEndDocument();

        return Money.Create(amount, currency);
    }
}
