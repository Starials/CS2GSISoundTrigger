using System.IO.Compression;
using System.Text;
using System.Text.Json;
using CS2GSISoundTrigger.Core.Models;
using Microsoft.Extensions.Logging;

namespace CS2GSISoundTrigger.Core.Services;

/// <summary>
/// Handles export/import of sound event mappings as ZIP archives.
/// ZIP structure:
///   mappings.json        — the mappings configuration
///   sounds/              — all referenced sound files
/// </summary>
public class ExportService : IExportService
{
    private readonly ILogger<ExportService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".wav"
    };

    /// <summary>
    /// After a successful import, contains the parsed mappings ready to add.
    /// </summary>
    public List<SoundEventMapping>? LastImportedMappings { get; private set; }

    public ExportService(ILogger<ExportService> logger)
    {
        _logger = logger;
    }

    public bool ExportToZip(string outputPath, IReadOnlyList<SoundEventMapping> mappings)
    {
        try
        {
            using var zipStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: false);

            // Write mappings.json
            var mappingsEntry = archive.CreateEntry("mappings.json", CompressionLevel.Optimal);
            using (var writer = new StreamWriter(mappingsEntry.Open(), new UTF8Encoding(false)))
            {
                var json = JsonSerializer.Serialize(mappings, JsonOptions);
                writer.Write(json);
            }

            // Write sound files (deduplicated by filename)
            var writtenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int soundCount = 0;

            foreach (var mapping in mappings)
            {
                if (string.IsNullOrWhiteSpace(mapping.SoundFilePath)
                    || !File.Exists(mapping.SoundFilePath))
                    continue;

                var fileName = Path.GetFileName(mapping.SoundFilePath);
                var entryName = $"sounds/{fileName}";

                if (!writtenFiles.Add(entryName))
                    continue;

                try
                {
                    var soundEntry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
                    using var fileStream = File.OpenRead(mapping.SoundFilePath);
                    using var entryStream = soundEntry.Open();
                    fileStream.CopyTo(entryStream);
                    soundCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to add sound file to export: {Path}", mapping.SoundFilePath);
                }
            }

            _logger.LogInformation("Exported {MappingCount} mappings and {SoundCount} sounds to {Path}",
                mappings.Count, soundCount, outputPath);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export to {Path}", outputPath);
            return false;
        }
    }

    public ImportResult ImportFromZip(string zipPath, string soundsDirectory)
    {
        LastImportedMappings = null;
        var result = new ImportResult();

        try
        {
            using var zipStream = new FileStream(zipPath, FileMode.Open, FileAccess.Read);
            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);

            // Validate: must have mappings.json
            var mappingsEntry = archive.GetEntry("mappings.json");
            if (mappingsEntry == null)
            {
                result.Success = false;
                result.Message = "导入失败：压缩包中未找到 mappings.json 配置文件。\n\n请确保文件格式正确。";
                return result;
            }

            // Parse mappings
            List<SoundEventMapping> importedMappings;
            try
            {
                using var reader = new StreamReader(mappingsEntry.Open(), Encoding.UTF8);
                var json = reader.ReadToEnd();
                importedMappings = JsonSerializer.Deserialize<List<SoundEventMapping>>(json, JsonOptions) ?? new();
            }
            catch (JsonException ex)
            {
                result.Success = false;
                result.Message = $"导入失败：mappings.json 格式无效。\n{ex.Message}";
                return result;
            }

            if (importedMappings.Count == 0)
            {
                result.Success = false;
                result.Message = "导入失败：配置文件中没有任何映射记录。";
                return result;
            }

            // Extract sound files from sounds/ folder in the ZIP
            var soundsEntries = archive.Entries
                .Where(e => e.FullName.StartsWith("sounds/", StringComparison.OrdinalIgnoreCase)
                            && !string.IsNullOrEmpty(e.Name))
                .ToList();

            Directory.CreateDirectory(soundsDirectory);

            int soundsExtracted = 0;
            var extractedFileMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var entry in soundsEntries)
            {
                var fileName = entry.Name;
                var targetPath = Path.Combine(soundsDirectory, fileName);

                if (!SupportedExtensions.Contains(Path.GetExtension(fileName)))
                {
                    _logger.LogWarning("Skipping unsupported sound file: {Name}", fileName);
                    continue;
                }

                try
                {
                    entry.ExtractToFile(targetPath, overwrite: true);
                    extractedFileMap[fileName] = targetPath;
                    soundsExtracted++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to extract sound file: {Name}", fileName);
                }
            }

            // Remap paths: regenerate IDs and update sound file paths to local
            foreach (var mapping in importedMappings)
            {
                mapping.Id = Guid.NewGuid().ToString("N")[..8];

                if (!string.IsNullOrWhiteSpace(mapping.SoundFilePath))
                {
                    var originalFileName = Path.GetFileName(mapping.SoundFilePath);
                    if (extractedFileMap.TryGetValue(originalFileName, out var newPath))
                    {
                        mapping.SoundFilePath = newPath;
                    }
                }
            }

            LastImportedMappings = importedMappings;

            result.Success = true;
            result.MappingsImported = importedMappings.Count;
            result.SoundsExtracted = soundsExtracted;
            result.Message = $"成功导入 {importedMappings.Count} 条映射，提取 {soundsExtracted} 个音效文件。";
        }
        catch (InvalidDataException ex)
        {
            result.Success = false;
            result.Message = $"导入失败：选择的文件不是有效的 ZIP 压缩包。\n{ex.Message}";
            _logger.LogWarning(ex, "Import failed: not a valid ZIP");
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"导入失败：{ex.Message}";
            _logger.LogError(ex, "Import failed");
        }

        return result;
    }
}
