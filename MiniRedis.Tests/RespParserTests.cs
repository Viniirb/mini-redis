using System.Buffers;
using System.Text;
using MiniRedis.Resp;

namespace MiniRedis.Tests;

public class RespParserTests
{
    private static ReadOnlySequence<byte> Bytes(string s) => new(Encoding.UTF8.GetBytes((s)));

    [Fact]
    public void Read_As_Complete_PING_And_Consumes_Everything()
    {
        var buffer = Bytes("*1\r\n$4\r\nPING\r\n");
        
        Assert.True(RespParser.TryReadingCommand(ref buffer, out var parts));
        Assert.Equal(["PING"], parts);
        Assert.Equal(0, buffer.Length);
    }

    [Fact]
    public void Truncate_Command_Consumes_Nothing()
    {
        var buffer = Bytes("*1\r\n$4\r\nPI");
        var sizeBefore = buffer.Length;
        
        Assert.False(RespParser.TryReadingCommand(ref buffer, out _));
        Assert.Equal(sizeBefore, buffer.Length);
    }

    [Fact]
    public void When_Two_Commands_Are_Issued_Together_They_Are_Executed_One_At_A_Time()
    {
        var buffer = Bytes("*1\r\n$4\r\nPING\r\n*2\r\n$4\r\nECHO\r\n$2\r\noi\r\n");
        
        Assert.True(RespParser.TryReadingCommand(ref buffer, out var first));
        Assert.True(RespParser.TryReadingCommand(ref buffer, out var second));
        Assert.Equal(["PING"], first);
        Assert.Equal(["ECHO", "oi"], second);
    }

    [Fact]
    public void Command_Divided_Into_Two_Memory_Blocks()
    {
        var buffer = Segments("*1\r\n$4\r\nPI", "NG\r\n");
        
        Assert.True(RespParser.TryReadingCommand(ref buffer, out var parts));
        Assert.Equal(["PING"], parts);
    }

    [Theory]
    [InlineData("PING\r\n")]
    [InlineData("*1\r\n#4\r\nPING\r\n")]
    [InlineData("*x\r\n")]
    public void Invalid_Entry_Resp_Exception(string entry)
    {
        var buffer = Bytes(entry);
        Assert.Throws<RespException>(() => RespParser.TryReadingCommand(ref buffer, out _));
    }
    
    #region Private methods

    private static ReadOnlySequence<byte> Segments(params string[] parts)
    {
        var first = new Segment(Encoding.UTF8.GetBytes(parts[0]));
        var last = first;

        foreach (var p in parts.Skip(1))
        {
            last = last.Attach(Encoding.UTF8.GetBytes(p));
        }

        return new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);
    }
    
    private sealed class Segment : ReadOnlySequenceSegment<byte>
    {
        public Segment(ReadOnlyMemory<byte> memory) => Memory = memory;

        public Segment Attach(ReadOnlyMemory<byte> memory)
        {
            var next = new Segment(memory) { RunningIndex =  RunningIndex +  Memory.Length };
            Next = next;
            return next;
        }
    }
    #endregion
}