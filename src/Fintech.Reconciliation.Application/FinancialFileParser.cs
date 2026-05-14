using System.Buffers;
using System.IO.Pipelines;
using System.Text;
using Fintech.Reconciliation.Domain;

namespace Fintech.Reconciliation.Application;

public class FinancialFileParser
{
    public async Task ParseAsync(Stream fileStream, Action<TransactionRecord> onRowProcessed)
    {
        var reader = PipeReader.Create(fileStream);

        while (true)
        {
            ReadResult result = await reader.ReadAsync();
            ReadOnlySequence<byte> buffer = result.Buffer;

            while (TryReadLine(ref buffer, out ReadOnlySequence<byte> line))
            {
                ProcessLine(line, onRowProcessed);
            }

            reader.AdvanceTo(buffer.Start, buffer.End);

            if (result.IsCompleted) break;
        }

        await reader.CompleteAsync();
    }

    private bool TryReadLine(ref ReadOnlySequence<byte> buffer, out ReadOnlySequence<byte> line)
    {
        SequencePosition? position = buffer.PositionOf((byte)'\n');

        if (position == null)
        {
            line = default;
            return false;
        }

        line = buffer.Slice(0, position.Value);
        buffer = buffer.Slice(buffer.GetPosition(1, position.Value));
        return true;
    }

    private void ProcessLine(ReadOnlySequence<byte> lineSequence, Action<TransactionRecord> onRowProcessed)
    {
        Span<char> chars = stackalloc char[(int)lineSequence.Length];
        Encoding.UTF8.GetChars(lineSequence.ToGenerateArray(), chars); 

        ReadOnlySpan<char> lineSpan = chars;
        
        var id = lineSpan.Slice(0, 10).Trim().ToString();
        var amountRaw = lineSpan.Slice(10, 10);
        var dateRaw = lineSpan.Slice(20, 8);

        if (decimal.TryParse(amountRaw, out decimal amount) && 
            DateTime.TryParseExact(dateRaw, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var date))
        {
            onRowProcessed(new TransactionRecord(id, amount / 100, date, "Conciliação Automática"));
        }
    }
}

public static class SequenceExtensions
{
    public static byte[] ToGenerateArray(this ReadOnlySequence<byte> sequence)
    {
        if (sequence.IsSingleSegment) return sequence.First.ToArray();
        return sequence.ToArray();
    }
}