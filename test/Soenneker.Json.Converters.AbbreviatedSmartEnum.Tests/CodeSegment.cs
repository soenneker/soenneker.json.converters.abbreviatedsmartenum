using System;
using System.Buffers;

namespace Soenneker.Json.Converters.AbbreviatedSmartEnum.Tests;

internal sealed class CodeSegment : ReadOnlySequenceSegment<byte>
{
    internal CodeSegment(ReadOnlyMemory<byte> memory) => Memory = memory;

    internal CodeSegment Append(ReadOnlyMemory<byte> memory)
    {
        var next = new CodeSegment(memory) { RunningIndex = RunningIndex + Memory.Length };
        Next = next;
        return next;
    }
}
