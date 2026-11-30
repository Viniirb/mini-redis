using System.Buffers;
using System.Buffers.Text;
using System.Text;

namespace MiniRedis.Resp;

public class RespParser
{
    private const int MaxElements = 1024 *  1024;
    private const int MaxBytesPerString = 512 * 1024 * 1024;

    public static bool TryReadingCommand(ref ReadOnlySequence<byte> buffer, out string[] parts)
    {
        parts = [];
        var reader = new SequenceReader<byte>(buffer);
        if (!reader.TryReadTo(out ReadOnlySpan<byte> row, "\r\n"u8))
            return false;
        if (row.IsEmpty || row[0] != (byte)'*')
            throw new RespException("esperava '*' no inicio do comando");

        var n = ReadInteger(row[1..]);
        if (n is < 0 or > MaxElements)
            throw new RespException("Tamanho de array inválido");

        var list = new string[n];
        for (var i = 0; i < n; i++)
        {
            if (!reader.TryReadTo(out row, "\r\n"u8))
                return false;
            if (row.IsEmpty || row[0] != (byte)'$')
                throw new RespException("esperava '$' antes de cada argumento");

            var size = ReadInteger(row[1..]);
            if (size is < 0 or > MaxBytesPerString)
                throw new RespException("tamanho do arqgumento invalido");
            
            if(reader.Remaining < size + 2)
                return false;

            list[i] = Encoding.UTF8.GetString(reader.UnreadSequence.Slice(0, size));
            reader.Advance(size);

            if (!reader.IsNext("\r\n"u8, advancePast: true))
                throw new RespException("esperava \\r\n depois do argumento");
        }

        buffer = buffer.Slice(reader.Position);
        parts = list;
        return true;
    }
    
    #region Private Methods

    private static int ReadInteger(ReadOnlySpan<byte> text)
    {
        if (!Utf8Parser.TryParse(text, out int value, out var bytesConsumed) || bytesConsumed < text.Length)
            throw new RespException("número invalido no protocolo");
        return value;
    } 
    
    #endregion
}