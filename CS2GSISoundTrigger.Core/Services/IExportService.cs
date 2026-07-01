namespace CS2GSISoundTrigger.Core.Services;

/// <summary>
/// Result of an import operation.
/// </summary>
public class ImportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int MappingsImported { get; set; }
    public int SoundsExtracted { get; set; }
}

/// <summary>
/// Service interface for exporting and importing sound event mappings.
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Exports all mappings and their sound files to a ZIP archive.
    /// </summary>
    /// <param name="outputPath">Destination path for the ZIP file.</param>
    /// <param name="mappings">The mappings to export.</param>
    /// <returns>True if successful.</returns>
    bool ExportToZip(string outputPath, IReadOnlyList<Models.SoundEventMapping> mappings);

    /// <summary>
    /// Imports mappings and sound files from a ZIP archive.
    /// </summary>
    /// <param name="zipPath">Path to the ZIP file to import.</param>
    /// <param name="soundsDirectory">Directory to extract sound files into.</param>
    /// <returns>Import result with details.</returns>
    ImportResult ImportFromZip(string zipPath, string soundsDirectory);
}
