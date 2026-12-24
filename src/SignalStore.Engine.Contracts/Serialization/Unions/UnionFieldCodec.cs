using System.Buffers;
using System.Runtime.CompilerServices;
using Orleans.Serialization.Buffers;
using Orleans.Serialization.Codecs;
using Orleans.Serialization.WireProtocol;
using SignalStore.Engine.Contracts.Serialization.Unions.Helpers;

namespace SignalStore.Engine.Contracts.Serialization.Unions;

public sealed class UnionFieldCodec<TUnion>(IFieldCodec<object> caseCodec) : IFieldCodec<TUnion> where TUnion : struct, IUnion
{
    const uint CaseFieldId = 0;

    public void WriteField<TBufferWriter>(ref Writer<TBufferWriter> writer, uint fieldIdDelta, Type? expectedType, TUnion value) where TBufferWriter : IBufferWriter<byte>
    {
        ReferenceCodec.MarkValueField(writer.Session);
        writer.WriteStartObject(fieldIdDelta, expectedType, typeof(TUnion));
        caseCodec.WriteField(ref writer, CaseFieldId, typeof(object), value.Value!);
        writer.WriteEndObject();
    }

    public TUnion ReadValue<TInput>(ref Reader<TInput> reader, Field field)
    {
        field.EnsureWireTypeTagDelimited();
        ReferenceCodec.MarkValueField(reader.Session);
        return ReadTheCaseSkippingUnknownFields(ref reader).ToUnion<TUnion>();
    }

    object? ReadTheCaseSkippingUnknownFields<TInput>(ref Reader<TInput> reader)
    {
        object? unionCase = null;
        uint fieldId = 0;
        for (var header = reader.ReadFieldHeader(); !header.IsEndBaseOrEndObject; header = reader.ReadFieldHeader())
        {
            fieldId += header.FieldIdDelta;
            if (fieldId == CaseFieldId)
            {
                unionCase = caseCodec.ReadValue(ref reader, header);
            }
            else
            {
                reader.ConsumeUnknownField(header);
            }
        }

        return unionCase;
    }
}
