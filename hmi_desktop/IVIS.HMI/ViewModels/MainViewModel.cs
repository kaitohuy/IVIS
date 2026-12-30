using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IVIS.HMI.Models;
using IVIS.HMI.Services;
using Microsoft.Win32;

namespace IVIS.HMI.ViewModels;

public sealed record SelectOption(string Value, string Label);

public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly VisionClientService _visionClient = new();
    private readonly SimulationCameraService _simCamera = new();
    private readonly RecipeService _recipeService;
    private readonly DatabaseService _dbService;
    private readonly PlcTcpService _plcService = new();
    private readonly string _ngImagesRoot;
    private readonly CancellationTokenSource _watchdogCts = new();
    private CancellationTokenSource? _autoCts;

    [ObservableProperty] private BitmapImage? _originalImage;
    [ObservableProperty] private BitmapImage? _processedImage;
    [ObservableProperty] private string _engineStatusText = "Hệ thống: Đang kiểm tra...";
    [ObservableProperty] private bool _isEngineOnline;
    [ObservableProperty] private bool _isAutoRunning;
    [ObservableProperty] private string _autoRunButtonText = "Chạy tự động";

    [ObservableProperty] private string _lastResultStatus = "SẴN SÀNG";
    [ObservableProperty] private int _lastDefectCount;
    [ObservableProperty] private double _lastCycleTimeMs;
    [ObservableProperty] private double _estimatedFps;
    [ObservableProperty] private string _lastPoseText = "Tọa độ Robot: Chưa có";
    [ObservableProperty] private string _plcStatusText = "PLC/Robot TCP: Chờ kết nối (127.0.0.1:9000)";
    [ObservableProperty] private string _currentFileName = "Chưa có ảnh";
    [ObservableProperty] private string _statusMessage = "Sẵn sàng vận hành";

    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _okCount;
    [ObservableProperty] private int _ngCount;
    [ObservableProperty] private double _yieldRate = 100.0;

    public ObservableCollection<RecipeConfig> Recipes { get; } = [];
    [ObservableProperty] private RecipeConfig? _selectedRecipe;
    public ObservableCollection<InspectionLogRow> RecentLogs { get; } = [];

    // Human-friendly dropdown options
    public SelectOption[] InspectionModes { get; } =
    [
        new("rule_based", "Thuật toán hình học (Rule-Based)"),
        new("dl_onnx", "AI Deep Learning (ONNX)"),
        new("hybrid", "Kết hợp (Rule + AI)")
    ];

    public SelectOption[] ThresholdModes { get; } =
    [
        new("adaptive", "Tự động theo vùng (Adaptive)"),
        new("otsu", "Tự động toàn ảnh (Otsu)"),
        new("fixed", "Ngưỡng cố định (Fixed)")
    ];

    [ObservableProperty] private string _selectedInspectionMode = "rule_based";
    [ObservableProperty] private string _selectedThresholdMode = "fixed";
    [ObservableProperty] private int _fixedThreshold = 120;
    [ObservableProperty] private int _blurKernel = 5;
    [ObservableProperty] private int _morphKernel = 3;
    [ObservableProperty] private int _minDefectArea = 150;
    [ObservableProperty] private double _mmPerPixel = 0.05;
    [ObservableProperty] private bool _useCalibration;
    [ObservableProperty] private bool _useClahe = true;
    [ObservableProperty] private bool _invertBinary = true;
    [ObservableProperty] private bool _enableRoi = true;
    [ObservableProperty] private bool _enablePlcTcp = true;
    [ObservableProperty] private int _intervalMs = 1800;

    public event Action<string, double, double, double, BitmapImage?>? InspectionCompleted;

    public MainViewModel()
    {
        var ivisRoot = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", ".."));

        _recipeService = new RecipeService(Path.Combine(ivisRoot, "recipes"));
        _dbService = new DatabaseService(Path.Combine(ivisRoot, "data", "ivis_logs.db"));
        _ngImagesRoot = Path.Combine(ivisRoot, "data", "ng_images");

        LoadRecipes();
        RefreshRecentLogs();

        var defaultSampleDir = Path.Combine(ivisRoot, "data", "sample_datasets", "demo_parts");
        if (Directory.Exists(defaultSampleDir))
        {
            var count = _simCamera.LoadFolder(defaultSampleDir);
            CurrentFileName = $"Đã nạp {count} ảnh mẫu (Bấm 'Kiểm tra 1 sản phẩm')";
        }

        _ = CheckHealthAsync();
        _ = RunWatchdogLoopAsync(_watchdogCts.Token);
    }

    partial void OnSelectedRecipeChanged(RecipeConfig? value)
    {
        if (value is null) return;
        var p = value.RuleParams;
        SelectedInspectionMode = p.InspectionMode;
        SelectedThresholdMode = p.ThresholdMode;
        FixedThreshold = p.FixedThreshold;
        BlurKernel = p.BlurKernel;
        MorphKernel = p.MorphKernel;
        MinDefectArea = p.MinDefectArea;
        MmPerPixel = p.MmPerPixel;
        UseCalibration = p.UseCalibration;
        UseClahe = p.UseClahe;
        InvertBinary = p.InvertBinary;
        EnableRoi = p.Roi.Enabled;
        StatusMessage = $"Đã nạp cấu hình: {value.Name}";
    }

    private void LoadRecipes()
    {
        Recipes.Clear();
        foreach (var r in _recipeService.LoadAllRecipes())
        {
            Recipes.Add(r);
        }
        if (Recipes.Count > 0)
        {
            SelectedRecipe = Recipes[0];
        }
    }

    private void RefreshRecentLogs()
    {
        RecentLogs.Clear();
        foreach (var row in _dbService.GetRecentLogs(12))
        {
            RecentLogs.Add(row);
        }
    }

    [RelayCommand]
    private void SaveRecipe()
    {
        var recipe = SelectedRecipe ?? new RecipeConfig { RecipeId = "custom_v1", Name = "Cấu hình tùy chỉnh" };
        recipe.RuleParams = BuildCurrentRuleParams();
        _recipeService.SaveRecipe(recipe);
        StatusMessage = $"Đã lưu cấu hình: {recipe.Name}";
    }

    [RelayCommand]
    private void ExportCsv()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"BaoCao_IVIS_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };
        if (dlg.ShowDialog() == true)
        {
            var count = _dbService.ExportToCsv(dlg.FileName);
            StatusMessage = $"Đã xuất {count} dòng báo cáo ra CSV.";
        }
    }

    [RelayCommand]
    private async Task CheckHealthAsync()
    {
        IsEngineOnline = await _visionClient.CheckHealthAsync();
        EngineStatusText = IsEngineOnline
            ? "Xử lý ảnh: Sẵn sàng"
            : "Xử lý ảnh: Mất kết nối (Hãy bật run_engine.bat)";
    }

    private async Task RunWatchdogLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                if (!IsAutoRunning)
                {
                    await CheckHealthAsync();
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    [RelayCommand]
    private void BrowseFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Chọn thư mục ảnh sản phẩm" };
        if (dialog.ShowDialog() == true)
        {
            var count = _simCamera.LoadFolder(dialog.FolderName);
            CurrentFileName = $"Đã nạp {count} ảnh từ {Path.GetFileName(dialog.FolderName)}";
        }
    }

    [RelayCommand]
    private async Task SingleTriggerAsync()
    {
        var nextPath = _simCamera.NextImage();
        if (nextPath is null)
        {
            CurrentFileName = "Thư mục chưa có ảnh.";
            return;
        }
        await InspectPathAsync(nextPath);
    }

    [RelayCommand]
    private void ToggleAutoRun()
    {
        if (IsAutoRunning)
        {
            _autoCts?.Cancel();
            IsAutoRunning = false;
            AutoRunButtonText = "Chạy tự động";
            return;
        }

        if (_simCamera.ImageCount == 0)
        {
            CurrentFileName = "Vui lòng chọn thư mục ảnh trước.";
            return;
        }

        IsAutoRunning = true;
        AutoRunButtonText = "Dừng băng chuyền";
        _autoCts = new CancellationTokenSource();
        _ = RunAutoLoopAsync(_autoCts.Token);
    }

    [RelayCommand]
    private void ResetStats()
    {
        TotalCount = 0;
        OkCount = 0;
        NgCount = 0;
        YieldRate = 100.0;
        StatusMessage = "Đã đặt lại thống kê ca.";
    }

    private async Task RunAutoLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var nextPath = _simCamera.NextImage();
                if (nextPath is not null)
                {
                    await InspectPathAsync(nextPath, ct);
                }
                await Task.Delay(Math.Max(200, IntervalMs), ct);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            IsAutoRunning = false;
            AutoRunButtonText = "Chạy tự động";
        }
    }

    private RuleParamsDto BuildCurrentRuleParams() => new()
    {
        InspectionMode = SelectedInspectionMode,
        ThresholdMode = SelectedThresholdMode,
        FixedThreshold = FixedThreshold,
        BlurKernel = BlurKernel,
        MorphKernel = MorphKernel,
        MinDefectArea = MinDefectArea,
        MmPerPixel = MmPerPixel,
        UseCalibration = UseCalibration,
        UseClahe = UseClahe,
        InvertBinary = InvertBinary,
        OnnxModelPath = SelectedRecipe?.RuleParams.OnnxModelPath ?? string.Empty,
        Roi = new RoiConfigDto
        {
            Enabled = EnableRoi,
            XPct = 0.15,
            YPct = 0.15,
            WPct = 0.7,
            HPct = 0.7
        }
    };

    private async Task InspectPathAsync(string imagePath, CancellationToken ct = default)
    {
        var fileName = Path.GetFileName(imagePath);
        CurrentFileName = fileName;
        var origBmp = LoadBitmapFromFile(imagePath);
        OriginalImage = origBmp;

        var recipeId = SelectedRecipe?.RecipeId ?? "default";
        var ruleParams = BuildCurrentRuleParams();

        try
        {
            var result = await _visionClient.InspectImageAsync(imagePath, ruleParams, ct);
            if (result is null) return;

            IsEngineOnline = true;
            EngineStatusText = "Xử lý ảnh: Sẵn sàng";

            LastResultStatus = result.Status == "OK" ? "ĐẠT (OK)" : "LỖI (NG)";
            LastDefectCount = result.DefectCount;
            LastCycleTimeMs = result.Timing.TotalMs;
            EstimatedFps = result.Timing.TotalMs > 0 ? Math.Round(1000.0 / result.Timing.TotalMs, 1) : 0;

            LastPoseText = result.Pose.Found
                ? $"Tọa độ Robot: X = {result.Pose.XMm:F1} mm, Y = {result.Pose.YMm:F1} mm, Góc = {result.Pose.AngleDeg:F1}°"
                : "Tọa độ Robot: Không xác định";

            _plcService.Enabled = EnablePlcTcp;
            var (plcSent, plcPayload) = await _plcService.SendResultAsync(
                result.Status, result.Pose.XMm, result.Pose.YMm, result.Pose.AngleDeg, ct);
            PlcStatusText = plcSent ? $"Đã gửi PLC: {plcPayload}" : "PLC/Robot TCP: Chờ kết nối (127.0.0.1:9000)";

            string savedNgPath = string.Empty;
            if (!string.IsNullOrEmpty(result.AnnotatedImageBase64))
            {
                ProcessedImage = LoadBitmapFromBase64(result.AnnotatedImageBase64);
                if (result.Status == "NG")
                {
                    savedNgPath = SaveNgAnnotatedImage(recipeId, fileName, result.AnnotatedImageBase64);
                }
            }

            InspectionCompleted?.Invoke(result.Status, result.Pose.XMm, result.Pose.YMm, result.Pose.AngleDeg, origBmp);

            _dbService.InsertLog(recipeId, fileName, result.Status, result.DefectCount, result.Timing.TotalMs, savedNgPath);
            RefreshRecentLogs();

            TotalCount++;
            if (result.Status == "OK") OkCount++;
            else NgCount++;

            YieldRate = TotalCount > 0 ? Math.Round(OkCount * 100.0 / TotalCount, 1) : 100.0;
            StatusMessage = result.Status == "NG" && !string.IsNullOrEmpty(savedNgPath)
                ? $"Đã lưu ảnh lỗi: {Path.GetFileName(savedNgPath)}"
                : $"Đã kiểm tra {fileName} ({result.Timing.TotalMs:F1} ms)";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            IsEngineOnline = false;
            EngineStatusText = "Xử lý ảnh: Lỗi kết nối";
            LastResultStatus = "LỖI KẾT NỐI";
            StatusMessage = ex.Message;
        }
    }

    private string SaveNgAnnotatedImage(string recipeId, string originalFileName, string base64Jpg)
    {
        var dayFolder = DateTime.Now.ToString("yyyy-MM-dd");
        var targetDir = Path.Combine(_ngImagesRoot, dayFolder, recipeId);
        Directory.CreateDirectory(targetDir);

        var baseName = Path.GetFileNameWithoutExtension(originalFileName);
        var outPath = Path.Combine(targetDir, $"{DateTime.Now:HHmmss_fff}_{baseName}_NG.jpg");
        File.WriteAllBytes(outPath, Convert.FromBase64String(base64Jpg));
        return outPath;
    }

    private static BitmapImage LoadBitmapFromFile(string path)
    {
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.UriSource = new Uri(path, UriKind.Absolute);
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }

    private static BitmapImage LoadBitmapFromBase64(string base64)
    {
        var bytes = Convert.FromBase64String(base64);
        using var ms = new MemoryStream(bytes);
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.StreamSource = ms;
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }

    public void Dispose()
    {
        _watchdogCts.Cancel();
        _watchdogCts.Dispose();
        _autoCts?.Cancel();
        _autoCts?.Dispose();
        _visionClient.Dispose();
    }
}
