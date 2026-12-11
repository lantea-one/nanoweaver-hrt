using System.Buffers.Binary;
using System.IO.Pipelines;
using NanoWeaverHrt.Models;
using NanoWeaverHrt.Pipelines;
using Xunit;

namespace NanoWeaverHrt.Tests.Pipelines;

/// <summary>Checks the parser against a DCD written and reopened independently with MDTraj 1.11.2.</summary>
/// <remarks>The fixture was written with DCDTrajectoryFile.write, the two frames below, and a cubic 20 Å box.</remarks>
public sealed class DcdInteroperabilityTests
{
    /// <summary>Gets the committed geometry fixture as produced by the external writer.</summary>
    private static byte[] Fixture => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "mdtraj-geometry.dcd"));

    /// <summary>Verifies every coordinate from the independently generated, unit-cell-bearing frames.</summary>
    /// <returns>A task completing when the parser consumes the last frame.</returns>
    [Fact]
    public async Task IndependentCharmmFixturePreservesCoordinatesAcrossReads()
    {
        // WHAT: Force several small reads across the binary record boundaries.
        // WHY: The source stream can split both the variable-length header and individual frames.
        // HOW: Feed the original fixture through a stream reader with a small segment size.
        using ChunkedMemoryStream stream = new(Fixture);
        PipeReader pipe = PipeReader.Create(stream);
        List<(long Index, AtomCoordinate[] Atoms)> frames = [];
        await new DcdPipeReader().ParseAsync(pipe, (index, atoms) =>
        {
            frames.Add((index, atoms.ToArray()));
            return ValueTask.CompletedTask;
        });
        await pipe.CompleteAsync();
        Assert.Equal(2, frames.Count);
        Assert.Equal(0, frames[0].Index);
        Assert.Equal(1, frames[1].Index);
        Assert.Equal([new(-1, 2.5f, 3), new(4, 5, 6)], frames[0].Atoms);
        Assert.Equal([new(7, 8, 9), new(10, 11, -12.5f)], frames[1].Atoms);
    }

    /// <summary>Verifies that unsupported variants and inconsistent record metadata are reported to the caller.</summary>
    /// <param name="offset">Byte offset of the standard DCD header field to replace.</param>
    /// <param name="value">Replacement little-endian control word or record marker.</param>
    /// <returns>A task completing after the rejected parse.</returns>
    [Theory]
    [InlineData(0, 0x54000000)]
    [InlineData(4, 0)]
    [InlineData(88, 80)]
    [InlineData(8, -1)]
    [InlineData(8, 3)]
    [InlineData(40, 1)]
    [InlineData(52, 1)]
    [InlineData(92, -1)]
    [InlineData(92, 65537)]
    [InlineData(96, 0)]
    [InlineData(260, 80)]
    [InlineData(264, 8)]
    [InlineData(272, 8)]
    public async Task UnsupportedOrInconsistentRecordIsReported(int offset, int value)
    {
        byte[] bytes = Fixture;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), value);
        using MemoryStream stream = new(bytes);
        PipeReader pipe = PipeReader.Create(stream);
        await Assert.ThrowsAsync<FormatException>(() => new DcdPipeReader().ParseAsync(pipe, (_, _) => ValueTask.CompletedTask));
        await pipe.CompleteAsync();
    }

    /// <summary>Verifies EOF handling at the header, title, and frame boundaries of an ordinary trajectory.</summary>
    /// <param name="length">Visible prefix length in bytes.</param>
    /// <returns>A task completing after the rejected parse.</returns>
    [Theory]
    [InlineData(0)]
    [InlineData(92)]
    [InlineData(120)]
    [InlineData(276)]
    [InlineData(380)]
    [InlineData(400)]
    public async Task TruncatedTrajectoryIsReported(int length)
    {
        using MemoryStream stream = new(Fixture, 0, length);
        PipeReader pipe = PipeReader.Create(stream);
        await Assert.ThrowsAsync<FormatException>(() => new DcdPipeReader().ParseAsync(pipe, (_, _) => ValueTask.CompletedTask));
        await pipe.CompleteAsync();
    }

    /// <summary>Limits each stream read so pooled segment capacity cannot hide a partial record.</summary>
    /// <param name="bytes">The original bytes from the independent writer.</param>
    private sealed class ChunkedMemoryStream(byte[] bytes) : MemoryStream(bytes)
    {
        /// <inheritdoc/>
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            // WHAT: Deliver at most 32 bytes for each request.
            // WHY: Exercise record assembly independently of local pool bucket sizes.
            // HOW: Restrict the destination passed to the normal MemoryStream implementation.
            return base.ReadAsync(buffer[..Math.Min(32, buffer.Length)], cancellationToken);
        }
    }
}
