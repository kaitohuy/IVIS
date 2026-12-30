using System.Text.Json.Serialization;

namespace IVIS.HMI.Models;

public sealed class RoiConfigDto
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("x_pct")]
    public double XPct { get; set; } = 0.1;

    [JsonPropertyName("y_pct")]
    public double YPct { get; set; } = 0.1;

    [JsonPropertyName("w_pct")]
    public double WPct { get; set; } = 0.8;

    [JsonPropertyName("h_pct")]
    public double HPct { get; set; } = 0.8;
}

public sealed class RuleParamsDto
{
    [JsonPropertyName("inspection_mode")]
    public string InspectionMode { get; set; } = "rule_based";

    [JsonPropertyName("blur_kernel")]
    public int BlurKernel { get; set; } = 5;

    [JsonPropertyName("use_clahe")]
    public bool UseClahe { get; set; } = true;

    [JsonPropertyName("clahe_clip")]
    public double ClaheClip { get; set; } = 2.0;

    [JsonPropertyName("threshold_mode")]
    public string ThresholdMode { get; set; } = "adaptive";

    [JsonPropertyName("fixed_threshold")]
    public int FixedThreshold { get; set; } = 127;

    [JsonPropertyName("invert_binary")]
    public bool InvertBinary { get; set; } = true;

    [JsonPropertyName("morph_kernel")]
    public int MorphKernel { get; set; } = 3;

    [JsonPropertyName("min_defect_area")]
    public int MinDefectArea { get; set; } = 120;

    [JsonPropertyName("max_defect_area")]
    public int MaxDefectArea { get; set; } = 50000;

    [JsonPropertyName("max_allowed_defects")]
    public int MaxAllowedDefects { get; set; } = 0;

    [JsonPropertyName("mm_per_pixel")]
    public double MmPerPixel { get; set; } = 0.05;

    [JsonPropertyName("use_calibration")]
    public bool UseCalibration { get; set; }

    [JsonPropertyName("onnx_model_path")]
    public string OnnxModelPath { get; set; } = string.Empty;

    [JsonPropertyName("onnx_conf_threshold")]
    public double OnnxConfThreshold { get; set; } = 0.35;

    [JsonPropertyName("roi")]
    public RoiConfigDto Roi { get; set; } = new();
}

public sealed class DefectItemDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("w")]
    public int W { get; set; }

    [JsonPropertyName("h")]
    public int H { get; set; }

    [JsonPropertyName("area")]
    public double Area { get; set; }

    [JsonPropertyName("cx")]
    public double Cx { get; set; }

    [JsonPropertyName("cy")]
    public double Cy { get; set; }

    [JsonPropertyName("label")]
    public string Label { get; set; } = "DEFECT";

    [JsonPropertyName("confidence")]
    public double? Confidence { get; set; }
}

public sealed class PoseResultDto
{
    [JsonPropertyName("found")]
    public bool Found { get; set; }

    [JsonPropertyName("x_px")]
    public double XPx { get; set; }

    [JsonPropertyName("y_px")]
    public double YPx { get; set; }

    [JsonPropertyName("x_mm")]
    public double XMm { get; set; }

    [JsonPropertyName("y_mm")]
    public double YMm { get; set; }

    [JsonPropertyName("angle_deg")]
    public double AngleDeg { get; set; }
}

public sealed class TimingBreakdownDto
{
    [JsonPropertyName("preprocess_ms")]
    public double PreprocessMs { get; set; }

    [JsonPropertyName("rule_ms")]
    public double RuleMs { get; set; }

    [JsonPropertyName("dl_ms")]
    public double DlMs { get; set; }

    [JsonPropertyName("calib_ms")]
    public double CalibMs { get; set; }

    [JsonPropertyName("render_ms")]
    public double RenderMs { get; set; }

    [JsonPropertyName("total_ms")]
    public double TotalMs { get; set; }
}

public sealed class InspectionResponseDto
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = "NG";

    [JsonPropertyName("defect_count")]
    public int DefectCount { get; set; }

    [JsonPropertyName("defects")]
    public List<DefectItemDto> Defects { get; set; } = [];

    [JsonPropertyName("pose")]
    public PoseResultDto Pose { get; set; } = new();

    [JsonPropertyName("timing")]
    public TimingBreakdownDto Timing { get; set; } = new();

    [JsonPropertyName("image_width")]
    public int ImageWidth { get; set; }

    [JsonPropertyName("image_height")]
    public int ImageHeight { get; set; }

    [JsonPropertyName("annotated_image_base64")]
    public string? AnnotatedImageBase64 { get; set; }
}
