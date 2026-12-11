using System.Buffers;
using System.Buffers.Binary;
using System.IO.Pipelines;
using NanoWeaverHrt.Abstractions;
using NanoWeaverHrt.Models;
using NanoWeaverHrt.Pipelines.Simd;

namespace NanoWeaverHrt.Pipelines;

/// <summary>
/// High-performance zero-allocation binary parser for the DCD (CHARMM/NAMD/LAMMPS) trajectory file format.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What is the DCD format:</strong> DCD is a standard binary format for storing molecular dynamics trajectories. 
/// Because it stores coordinates as raw 32-bit floating-point numbers in Fortran-unformatted binary blocks rather 
/// than ASCII characters, it is significantly more compact and faster to parse than plain-text formats like XYZ.
/// </para>
/// <para>
/// <strong>Binary Frame Structure:</strong>
/// In DCD files, coordinates for each frame are stored in three sequential contiguous blocks:
/// <list type="bullet">
/// <item><description>Block 1: All X coordinates for atoms 1..N (N * 4 bytes)</description></item>
/// <item><description>Block 2: All Y coordinates for atoms 1..N (N * 4 bytes)</description></item>
/// <item><description>Block 3: All Z coordinates for atoms 1..N (N * 4 bytes)</description></item>
/// </list>
/// </para>
/// </remarks>
public sealed class DcdPipeReader : ITrajectoryParser
{
    /// <inheritdoc/>
    public string FormatName => "DCD";

    /// <inheritdoc/>
    public async Task ParseAsync(
        PipeReader reader,
        FrameParsedCallback onFrameAvailable,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(onFrameAvailable);

        long frameIndex = 0;
        int numberOfAtoms = 0;
        int declaredFrames = 0;
        bool headerParsed = false;
        bool hasUnitCell = false;

        float[] rentedX = Array.Empty<float>();
        float[] rentedY = Array.Empty<float>();
        float[] rentedZ = Array.Empty<float>();
        AtomCoordinate[] atomBuffer = Array.Empty<AtomCoordinate>();

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                ReadResult result = await reader.ReadAsync(cancellationToken);
                ReadOnlySequence<byte> buffer = result.Buffer;

                // -------------------------------------------------------------
                // STAGE 1: Parse DCD Binary Header
                // -------------------------------------------------------------
                if (!headerParsed)
                {
                    // WHAT: Keep the entire header available until the last atom-count marker arrives.
                    // WHY: A nonterminal read can end inside any of the three Fortran records.
                    // HOW: TryParseHeader advances a local cursor. Only commit its position on success.
                    SequenceReader<byte> seqReader = new(buffer);
                    if (!TryParseHeader(ref seqReader, out numberOfAtoms, out hasUnitCell, out declaredFrames))
                    {
                        reader.AdvanceTo(buffer.Start, buffer.End);
                        if (result.IsCompleted)
                        {
                            throw new FormatException("Incomplete DCD header.");
                        }
                        continue;
                    }

                    buffer = buffer.Slice(seqReader.Position);
                    headerParsed = true;
                }

                // -------------------------------------------------------------
                // STAGE 2: Parse Consecutive Binary Coordinate Frames
                // -------------------------------------------------------------
                while (!buffer.IsEmpty)
                {
                    // Calculate required bytes for a complete frame:
                    // Optional unit cell: 4-byte Fortran marker + 48 bytes (6 doubles) + 4-byte marker = 56 bytes
                    // X Block: 4 marker + (N * 4) + 4 marker = 8 + (N * 4)
                    // Y Block: 8 + (N * 4)
                    // Z Block: 8 + (N * 4)
                    // WHAT: Sizes the frame in 64-bit arithmetic rather than 32-bit.
                    // WHY:  A header-declared atom count multiplied by 12 bytes plus record markers can overflow an
                    //       int and wrap negative, after which buffer.Slice(0, negative) throws instead of rejecting
                    //       the file (finding H4). TryParseHeader already caps the count, so this is belt and braces
                    //       that costs nothing.
                    // HOW:  Every term is widened to long, matching ReadOnlySequence<byte>.Length and Slice overloads.
                    long framePayloadBytes = (hasUnitCell ? 56L : 0L) + (3L * (8L + ((long)numberOfAtoms * 4L)));

                    if (buffer.Length < framePayloadBytes)
                    {
                        // Buffer does not yet contain a complete binary frame
                        break;
                    }

                    // WHAT: Rents the three dimension arrays and the interleaved coordinate buffer on first use.
                    // WHY:  Renting at header-parse time let a twenty-byte file with a large declared atom count
                    //       dictate a multi-gigabyte allocation (finding H4). Deferring until a whole frame is
                    //       actually buffered means the file must genuinely supply numberOfAtoms * 12 bytes of
                    //       coordinates before that much memory is reserved.
                    // HOW:  The DCD header fixes the atom count for the entire stream, so this rents exactly once;
                    //       the guard is false for every frame after the first. The finally block returns all four.
                    if (atomBuffer.Length < numberOfAtoms)
                    {
                        rentedX = ArrayPool<float>.Shared.Rent(numberOfAtoms);
                        rentedY = ArrayPool<float>.Shared.Rent(numberOfAtoms);
                        rentedZ = ArrayPool<float>.Shared.Rent(numberOfAtoms);
                        atomBuffer = ArrayPool<AtomCoordinate>.Shared.Rent(numberOfAtoms);
                    }

                    SequenceReader<byte> frameSeq = new(buffer.Slice(0, framePayloadBytes));

                    // Skip unit cell block if present (contains periodic box dimensions)
                    if (hasUnitCell)
                    {
                        frameSeq.TryReadLittleEndian(out int ucMarker);
                        frameSeq.Advance(48);
                        frameSeq.TryReadLittleEndian(out int ucTrail);
                        if (ucMarker != 48 || ucTrail != 48)
                        {
                            throw new FormatException("Expected a DCD unit-cell record containing six doubles.");
                        }
                    }

                    // WHAT: Decode three planar coordinate arrays before exposing a frame.
                    // WHY: A missing or damaged axis would misrepresent every point downstream.
                    // HOW: Validate each axis record and interleave its floats into pooled coordinates.
                    ReadCoordinateBlock(ref frameSeq, rentedX.AsSpan(0, numberOfAtoms));
                    ReadCoordinateBlock(ref frameSeq, rentedY.AsSpan(0, numberOfAtoms));
                    ReadCoordinateBlock(ref frameSeq, rentedZ.AsSpan(0, numberOfAtoms));
                    SimdCoordinateParser.InterleaveCoordinatesSimd(
                        rentedX.AsSpan(0, numberOfAtoms),
                        rentedY.AsSpan(0, numberOfAtoms),
                        rentedZ.AsSpan(0, numberOfAtoms),
                        atomBuffer.AsSpan(0, numberOfAtoms));
                    await onFrameAvailable(frameIndex++, atomBuffer.AsSpan(0, numberOfAtoms));

                    // Advance buffer past this completed frame
                    buffer = buffer.Slice(framePayloadBytes);
                }

                bool incompleteFrame = !buffer.IsEmpty;
                reader.AdvanceTo(buffer.Start, buffer.End);
                if (result.IsCompleted)
                {
                    if (incompleteFrame || (declaredFrames > 0 && frameIndex != declaredFrames))
                    {
                        throw new FormatException("DCD coordinate frames are incomplete or disagree with the declared frame count.");
                    }
                    break;
                }
            }
        }
        finally
        {
            // Return all rented buffers to pools
            if (rentedX.Length > 0) ArrayPool<float>.Shared.Return(rentedX);
            if (rentedY.Length > 0) ArrayPool<float>.Shared.Return(rentedY);
            if (rentedZ.Length > 0) ArrayPool<float>.Shared.Return(rentedZ);
            if (atomBuffer.Length > 0) ArrayPool<AtomCoordinate>.Shared.Return(atomBuffer);
        }
    }

    /// <summary>
    /// Reads and validates the binary header of a DCD trajectory stream.
    /// </summary>
    /// <param name="reader">The sequence reader positioned at the start of the stream.</param>
    /// <param name="atomCount">The extracted number of atoms in the trajectory.</param>
    /// <param name="hasUnitCell">True if the trajectory includes periodic box dimensions in each frame.</param>
    /// <param name="declaredFrames">The frame count recorded by the writer, or zero if unspecified.</param>
    /// <returns>True for a complete header, or false if another read is needed.</returns>
    /// <remarks>Supports little-endian 32-bit coordinate records with three axes and no fixed atoms.</remarks>
    private static bool TryParseHeader(ref SequenceReader<byte> reader, out int atomCount, out bool hasUnitCell, out int declaredFrames)
    {
        atomCount = 0;
        hasUnitCell = false;
        declaredFrames = 0;

        // WHAT: Read the first Fortran record, including both size markers.
        // WHY: Its 84-byte payload contains CORD and twenty control words. X-PLOR stores
        //      a double timestep across words 9 and 10; only CHARMM uses word 10 as a flag.
        // HOW: Copy the fixed prefix once, even if it spans multiple input segments.
        Span<byte> header = stackalloc byte[92];
        if (!reader.TryCopyTo(header)) return false;
        reader.Advance(header.Length);
        if (BinaryPrimitives.ReadInt32LittleEndian(header) != 84 ||
            !header.Slice(4, 4).SequenceEqual("CORD"u8) ||
            BinaryPrimitives.ReadInt32LittleEndian(header[88..]) != 84)
        {
            throw new FormatException("Expected a little-endian 32-bit DCD CORD header.");
        }
        declaredFrames = BinaryPrimitives.ReadInt32LittleEndian(header[8..]);
        if (declaredFrames < 0)
        {
            throw new FormatException("Invalid DCD frame count.");
        }
        bool charmm = BinaryPrimitives.ReadInt32LittleEndian(header[84..]) != 0;
        if (BinaryPrimitives.ReadInt32LittleEndian(header[40..]) != 0 ||
            (charmm && BinaryPrimitives.ReadInt32LittleEndian(header[52..]) != 0))
        {
            throw new FormatException("DCD fixed atoms and fourth coordinate dimensions are unsupported.");
        }
        hasUnitCell = charmm && BinaryPrimitives.ReadInt32LittleEndian(header[48..]) != 0;

        // WHAT: Read the title and NATOM records in sequence.
        // WHY: The title contains a count followed by 80-byte text fields; NATOM sizes each axis.
        // HOW: Bound the variable record before advancing and check both enclosing lengths.
        if (!reader.TryReadLittleEndian(out int titleLength)) return false;
        if (titleLength < 4 || titleLength > 65536)
        {
            throw new FormatException("Invalid DCD title block length.");
        }
        if (reader.Remaining < (long)titleLength + 16) return false;
        reader.TryReadLittleEndian(out int titleCount);
        if (4L + 80L * titleCount != titleLength)
        {
            throw new FormatException("The DCD title count and record length disagree.");
        }
        reader.Advance(titleLength - 4);
        reader.TryReadLittleEndian(out int trailingTitle);
        reader.TryReadLittleEndian(out int leadingAtomCount);
        reader.TryReadLittleEndian(out atomCount);
        reader.TryReadLittleEndian(out int trailingAtomCount);
        if (trailingTitle != titleLength || leadingAtomCount != 4 || trailingAtomCount != 4 ||
            !TrajectoryFrameBuffer.IsPlausibleAtomCount(atomCount))
        {
            throw new FormatException("Invalid DCD title or atom-count record.");
        }
        return true;
    }

    /// <summary>
    /// Reads and validates a single Fortran-unformatted block of contiguous 32-bit floats into the target coordinate span.
    /// </summary>
    /// <param name="reader">The sequence reader positioned at the Fortran record marker.</param>
    /// <param name="destination">The destination span to populate with floats.</param>
    /// <remarks>The caller buffers a full frame before decoding its axes.</remarks>
    private static void ReadCoordinateBlock(ref SequenceReader<byte> reader, Span<float> destination)
    {
        // Read leading Fortran block size marker (4 bytes)
        reader.TryReadLittleEndian(out int blockMarker);
        if (blockMarker != destination.Length * 4)
        {
            throw new FormatException("Unexpected DCD coordinate record size.");
        }

        // WHAT: Reads raw float bytes into destination span.
        // WHY:  Avoids intermediate memory copies.
        // HOW:  Reads byte slice and converts little-endian integers to floats in-place.
        for (int i = 0; i < destination.Length; i++)
        {
            reader.TryReadLittleEndian(out int rawBits);
            destination[i] = BitConverter.Int32BitsToSingle(rawBits);
        }

        // Read trailing Fortran block size marker (4 bytes)
        reader.TryReadLittleEndian(out int trailingMarker);
        if (trailingMarker != blockMarker)
        {
            throw new FormatException("Mismatched DCD coordinate record markers.");
        }
    }
}
