using System.Collections.Frozen;
using NanoWeaverHrt.Abstractions;

namespace NanoWeaverHrt.Pipelines;

/// <summary>Identifies coordinate files and selects the reader that consumes their format.</summary>
/// <remarks>Simulation inputs and dataset sidecars can share the directory with trajectories.</remarks>
internal static class TrajectoryFilePolicy
{
    /// <summary>Maps each supported filename suffix to the format reported by its parser.</summary>
    internal static readonly FrozenDictionary<string, string> Formats = new Dictionary<string, string>
    {
        [".xyz"] = "XYZ",
        [".dcd"] = "DCD",
        [".dump"] = "LAMMPS_CUSTOM",
        [".lammpstrj"] = "LAMMPS_CUSTOM",
        [".custom"] = "LAMMPS_CUSTOM",
        [".lammps"] = "LAMMPS_CUSTOM"
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>Finds the format a trajectory parser can read from a file name.</summary>
    /// <param name="fileName">Name of the file to classify.</param>
    /// <returns>The parser's format name, or null for a non-trajectory file.</returns>
    internal static string? GetFormatName(string fileName) => Formats.GetValueOrDefault(Path.GetExtension(fileName));

    /// <summary>Selects the existing parser instance for a coordinate file.</summary>
    /// <param name="fileName">Name of the requested trajectory.</param>
    /// <param name="xyz">Reader for XYZ text coordinates.</param>
    /// <param name="dcd">Reader for binary DCD coordinates.</param>
    /// <param name="lammps">Reader for LAMMPS custom dump coordinates.</param>
    /// <returns>The corresponding parser instance.</returns>
    /// <exception cref="FormatException">The requested suffix has no coordinate reader.</exception>
    internal static ITrajectoryParser SelectParser(string fileName, XyzPipeReader xyz, DcdPipeReader dcd, LammpsCustomPipeReader lammps)
    {
        // WHAT: Resolve the reader using the same classification that feeds the browser and download API.
        // WHY: Treating an unknown extension as text can yield empty results for an unrelated file.
        // HOW: Choose the injected reader for the format and reject anything outside the catalog.
        return GetFormatName(fileName) switch
        {
            "XYZ" => xyz,
            "DCD" => dcd,
            "LAMMPS_CUSTOM" => lammps,
            _ => throw new FormatException("Unsupported trajectory filename extension.")
        };
    }
}
