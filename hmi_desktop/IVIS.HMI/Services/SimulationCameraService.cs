using System.IO;

namespace IVIS.HMI.Services;

public sealed class SimulationCameraService
{
    private static readonly string[] SupportedExtensions = [".jpg", ".jpeg", ".png", ".bmp"];
    private string[] _files = [];
    private int _index;

    public string CurrentFolder { get; private set; } = string.Empty;
    public int ImageCount => _files.Length;

    public int LoadFolder(string folderPath)
    {
        if (!Directory.Exists(folderPath))
        {
            _files = [];
            CurrentFolder = string.Empty;
            return 0;
        }

        _files = Directory
            .EnumerateFiles(folderPath)
            .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        _index = 0;
        CurrentFolder = folderPath;
        return _files.Length;
    }

    public string? NextImage()
    {
        if (_files.Length == 0) return null;
        var path = _files[_index];
        _index = (_index + 1) % _files.Length;
        return path;
    }
}
