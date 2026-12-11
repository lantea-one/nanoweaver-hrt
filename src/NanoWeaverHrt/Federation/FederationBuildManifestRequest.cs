using System.ComponentModel;
using System.Text.Json.Serialization;
using Swashbuckle.AspNetCore.Annotations;
using NanoWeaverHrt.Swagger;

namespace NanoWeaverHrt.Federation;

/// <summary>
/// Request payload for building a P2P federation manifest for a trajectory file.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What is this:</strong> The caller selects a local trajectory file. The node supplies its publishing identity and signs the manifest with its own key.
/// </para>
/// <para>
/// <strong>Why this design:</strong> Enables verifiable P2P trajectory distribution across sovereign research nodes.
/// </para>
/// </remarks>
[SwaggerSchema(Title = "FederationBuildManifestRequest", Description = "Request payload for building a P2P federation manifest.")]
public sealed record FederationBuildManifestRequest : IExamplesProvider<FederationBuildManifestRequest>
{
    /// <summary>
    /// Target trajectory filename within shared data storage.
    /// </summary>
    [Description("Target trajectory filename within shared data storage.")]
    [JsonPropertyName("trajectoryFileName")]
    public string TrajectoryFileName { get; init; } = string.Empty;

    /// <summary>
    /// Generates a representative example instance of <see cref="FederationBuildManifestRequest"/> for OpenAPI documentation.
    /// </summary>
    /// <returns>A populated request example.</returns>
    public FederationBuildManifestRequest GetExamples() => new()
    {
        TrajectoryFileName = "geometry.xyz"
    };
}
