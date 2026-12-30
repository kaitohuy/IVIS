using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace IVIS.HMI.Views;

public partial class RobotConveyor3DControl : UserControl
{
    private enum SimPhase
    {
        Idle,
        ConveyorIn,
        Inspecting,
        PassOk,
        RobotApproach,
        RobotLift,
        RobotSwingToBin,
        RobotDrop
    }

    private readonly DispatcherTimer _timer;
    private SimPhase _phase = SimPhase.Idle;
    private double _phaseProgress;

    private string _currentStatus = "OK";
    private double _targetXNorm;
    private double _targetZNorm;
    private double _targetAngleDeg;

    // Product transforms
    private readonly TranslateTransform3D _partTranslate = new(-4.2, 0.54, 0);
    private readonly RotateTransform3D _partRotate = new(new AxisAngleRotation3D(new Vector3D(0, 1, 0), 0));
    private readonly TranslateTransform3D _beltStripesTranslate = new(0, 0, 0);
    private double _beltOffset;

    private GeometryModel3D? _partBodyModel;
    private GeometryModel3D? _partTopFaceModel;
    private GeometryModel3D? _ringLightModel;

    // Robot joints (Pedestal at x=0, z=-2.45)
    private readonly AxisAngleRotation3D _baseYaw = new(new Vector3D(0, 1, 0), -45);
    private readonly AxisAngleRotation3D _shoulderPitch = new(new Vector3D(0, 0, 1), 65);
    private readonly AxisAngleRotation3D _elbowPitch = new(new Vector3D(0, 0, 1), -110);
    private readonly AxisAngleRotation3D _wristYaw = new(new Vector3D(0, 1, 0), 0);

    private double _curBaseYaw = -45;
    private double _curShoulder = 65;
    private double _curElbow = -110;

    public RobotConveyor3DControl()
    {
        InitializeComponent();
        BuildScene();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    public void TriggerInspectionAnimation(string status, double xMm, double yMm, double angleDeg, BitmapImage? partTexture = null)
    {
        _currentStatus = status;
        _targetXNorm = Math.Clamp((xMm - 16.0) / 30.0, -0.45, 0.45);
        _targetZNorm = Math.Clamp((yMm - 12.0) / 24.0, -0.45, 0.45);
        _targetAngleDeg = angleDeg;

        SetPartBodyColor(Color.FromRgb(148, 163, 184));
        if (partTexture is not null && _partTopFaceModel is not null)
        {
            _partTopFaceModel.Material = new DiffuseMaterial(new ImageBrush(partTexture));
        }

        SetRingLightColor(Colors.DeepSkyBlue);

        _partRotate.Rotation = new AxisAngleRotation3D(new Vector3D(0, 1, 0), _targetAngleDeg);
        _partTranslate.OffsetX = -4.2;
        _partTranslate.OffsetY = 0.54;
        _partTranslate.OffsetZ = _targetZNorm;

        _phase = SimPhase.ConveyorIn;
        _phaseProgress = 0;

        TargetPoseText.Text = $"Tọa độ gắp: ({xMm:F1}, {yMm:F1}) mm | {angleDeg:F1}°";
        RobotStateText.Text = "Trạng thái: ĐANG ĐƯA VÀO VÙNG SOI";
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_phase == SimPhase.Idle) return;

        _phaseProgress += 0.036;
        var t = Math.Min(1.0, _phaseProgress);

        // Move conveyor belt stripes during conveyor motion
        if (_phase is SimPhase.ConveyorIn or SimPhase.PassOk)
        {
            _beltOffset = (_beltOffset + 0.07) % 1.0;
            _beltStripesTranslate.OffsetX = _beltOffset;
        }

        switch (_phase)
        {
            case SimPhase.ConveyorIn:
                _partTranslate.OffsetX = Lerp(-4.2, _targetXNorm, EaseOut(t));
                if (t >= 1.0)
                {
                    _phase = SimPhase.Inspecting;
                    _phaseProgress = 0;
                    SetRingLightColor(_currentStatus == "OK" ? Colors.LimeGreen : Colors.Red);
                    SetPartBodyColor(_currentStatus == "OK" ? Color.FromRgb(34, 197, 94) : Color.FromRgb(239, 68, 68));
                    RobotStateText.Text = _currentStatus == "OK"
                        ? "Trạng thái: ĐẠT (OK) -> CHO ĐI QUA"
                        : "Trạng thái: LỖI (NG) -> ROBOT ĐANG VƯƠN GẮP";
                }
                break;

            case SimPhase.Inspecting:
                if (t >= 1.0)
                {
                    _phase = _currentStatus == "OK" ? SimPhase.PassOk : SimPhase.RobotApproach;
                    _phaseProgress = 0;
                }
                break;

            case SimPhase.PassOk:
                _partTranslate.OffsetX = Lerp(_targetXNorm, 4.4, t);
                SetRobotPose(-45, 65, -110, 0, 0.14);
                if (t >= 1.0)
                {
                    _phase = SimPhase.Idle;
                    RobotStateText.Text = "Trạng thái: ĐANG CHỜ (Sản phẩm OK đã qua)";
                    SetRingLightColor(Colors.DimGray);
                }
                break;

            case SimPhase.RobotApproach:
                var pickYaw = -90.0 + _targetXNorm * 16.0;
                SetRobotPose(pickYaw, 38, -86, _targetAngleDeg, 0.22);
                if (t >= 1.0)
                {
                    _phase = SimPhase.RobotLift;
                    _phaseProgress = 0;
                    RobotStateText.Text = "Trạng thái: ĐANG KẸP & NHẤC SẢN PHẨM LỖI";
                }
                break;

            case SimPhase.RobotLift:
                SetRobotPose(-90.0 + _targetXNorm * 16.0, 62, -96, _targetAngleDeg, 0.22);
                _partTranslate.OffsetY = Lerp(0.54, 1.95, EaseOut(t));
                if (t >= 1.0)
                {
                    _phase = SimPhase.RobotSwingToBin;
                    _phaseProgress = 0;
                    RobotStateText.Text = "Trạng thái: ĐANG ĐƯA VÀO THÙNG LỖI";
                }
                break;

            case SimPhase.RobotSwingToBin:
                // Reject bin is at (x=2.2, z=-2.0), pedestal at (0, -2.45) -> yaw ~ +12 deg
                SetRobotPose(12, 46, -88, 0, 0.18);
                var rad = _curBaseYaw * Math.PI / 180.0;
                const double reach = 2.25;
                _partTranslate.OffsetX = Math.Cos(rad) * reach;
                _partTranslate.OffsetZ = -2.45 - Math.Sin(rad) * reach;
                _partTranslate.OffsetY = 1.75;
                if (t >= 1.0)
                {
                    _phase = SimPhase.RobotDrop;
                    _phaseProgress = 0;
                    RobotStateText.Text = "Trạng thái: ĐÃ THẢ VÀO THÙNG LỖI";
                }
                break;

            case SimPhase.RobotDrop:
                _partTranslate.OffsetY = Lerp(1.75, 0.35, t);
                SetRobotPose(-45, 65, -110, 0, 0.15);
                if (t >= 1.0)
                {
                    _phase = SimPhase.Idle;
                    RobotStateText.Text = "Trạng thái: ĐANG CHỜ (Đã loại sản phẩm NG)";
                    SetRingLightColor(Colors.DimGray);
                }
                break;
        }
    }

    private void SetRobotPose(double targetYaw, double targetShoulder, double targetElbow, double wristAngle, double lerpFactor)
    {
        _curBaseYaw = Lerp(_curBaseYaw, targetYaw, lerpFactor);
        _curShoulder = Lerp(_curShoulder, targetShoulder, lerpFactor);
        _curElbow = Lerp(_curElbow, targetElbow, lerpFactor);

        _baseYaw.Angle = _curBaseYaw;
        _shoulderPitch.Angle = _curShoulder;
        _elbowPitch.Angle = _curElbow;
        _wristYaw.Angle = wristAngle;
    }

    private void BuildScene()
    {
        var envGroup = new Model3DGroup();

        // Factory floor
        envGroup.Children.Add(CreateBox(0, -0.22, -0.7, 10.8, 0.1, 6.8, Color.FromRgb(16, 23, 36)));

        // Conveyor belt & aluminum side rails
        envGroup.Children.Add(CreateBox(0, 0.25, 0, 9.2, 0.22, 1.8, Color.FromRgb(30, 38, 50)));
        envGroup.Children.Add(CreateBox(0, 0.38, -0.95, 9.2, 0.16, 0.1, Color.FromRgb(100, 116, 139)));
        envGroup.Children.Add(CreateBox(0, 0.38, 0.95, 9.2, 0.16, 0.1, Color.FromRgb(100, 116, 139)));

        // Conveyor end rollers & legs
        envGroup.Children.Add(CreateCylinder(-4.6, 0.25, 0, 0.14, 1.85, Color.FromRgb(148, 163, 184), rotateX: true));
        envGroup.Children.Add(CreateCylinder(4.6, 0.25, 0, 0.14, 1.85, Color.FromRgb(148, 163, 184), rotateX: true));
        foreach (var lx in new[] { -3.8, 0.0, 3.8 })
        {
            envGroup.Children.Add(CreateBox(lx, 0.0, -0.82, 0.16, 0.48, 0.16, Color.FromRgb(71, 85, 105)));
            envGroup.Children.Add(CreateBox(lx, 0.0, 0.82, 0.16, 0.48, 0.16, Color.FromRgb(71, 85, 105)));
        }

        // Overhead Camera Gantry mounted on the BACK rail (z = -1.08) so front view is 100% clear!
        envGroup.Children.Add(CreateBox(0, 1.65, -1.08, 0.18, 2.9, 0.18, Color.FromRgb(71, 85, 105)));
        envGroup.Children.Add(CreateBox(0, 3.05, -0.54, 0.18, 0.18, 1.25, Color.FromRgb(71, 85, 105)));
        envGroup.Children.Add(CreateBox(0, 2.75, 0, 0.42, 0.52, 0.42, Color.FromRgb(30, 41, 59))); // Industrial Camera
        envGroup.Children.Add(CreateCylinder(0, 2.42, 0, 0.14, 0.22, Color.FromRgb(15, 23, 42))); // Lens

        _ringLightModel = CreateBox(0, 2.28, 0, 0.62, 0.07, 0.62, Colors.DimGray);
        envGroup.Children.Add(_ringLightModel);

        // NG Reject Bin at (x=2.2, z=-2.0), clear of idle arm and conveyor
        envGroup.Children.Add(CreateBox(2.2, 0.04, -2.0, 1.5, 0.08, 1.3, Color.FromRgb(127, 29, 29)));
        envGroup.Children.Add(CreateBox(2.2, 0.36, -2.62, 1.5, 0.62, 0.08, Color.FromRgb(185, 28, 28)));
        envGroup.Children.Add(CreateBox(2.2, 0.36, -1.38, 1.5, 0.62, 0.08, Color.FromRgb(185, 28, 28)));
        envGroup.Children.Add(CreateBox(1.48, 0.36, -2.0, 0.08, 0.62, 1.3, Color.FromRgb(185, 28, 28)));
        envGroup.Children.Add(CreateBox(2.92, 0.36, -2.0, 0.08, 0.62, 1.3, Color.FromRgb(185, 28, 28)));

        EnvironmentVisual.Content = envGroup;

        // Animated belt stripes
        var stripesGroup = new Model3DGroup();
        for (double sx = -4.0; sx <= 4.0; sx += 1.0)
        {
            stripesGroup.Children.Add(CreateBox(sx, 0.37, 0, 0.08, 0.02, 1.68, Color.FromRgb(51, 65, 85)));
        }
        stripesGroup.Transform = _beltStripesTranslate;
        BeltStripesVisual.Content = stripesGroup;

        // Product Box (Body + Textured Top Face showing real 2D part image)
        var partGroup = new Model3DGroup();
        _partBodyModel = CreateBox(0, 0, 0, 0.78, 0.30, 0.78, Color.FromRgb(148, 163, 184));
        _partTopFaceModel = CreateTopQuad(0, 0.155, 0, 0.74, 0.74, Colors.LightGray);
        partGroup.Children.Add(_partBodyModel);
        partGroup.Children.Add(_partTopFaceModel);

        var partTransform = new Transform3DGroup();
        partTransform.Children.Add(_partRotate);
        partTransform.Children.Add(_partTranslate);
        partGroup.Transform = partTransform;
        PartVisual.Content = partGroup;

        // Articulated Robot Arm at (0, 0, -2.45)
        var robotRoot = new Model3DGroup();
        robotRoot.Children.Add(CreateCylinder(0, 0.35, -2.45, 0.42, 0.75, Color.FromRgb(51, 65, 85)));

        var turretGroup = new Model3DGroup();
        turretGroup.Children.Add(CreateCylinder(0, 0.85, 0, 0.32, 0.35, Color.FromRgb(234, 179, 8)));

        var upperArmGroup = new Model3DGroup();
        upperArmGroup.Children.Add(CreateCylinder(0, 0, 0, 0.20, 0.34, Color.FromRgb(71, 85, 105), rotateX: true));
        upperArmGroup.Children.Add(CreateBox(0.9, 0, 0, 1.8, 0.22, 0.22, Color.FromRgb(245, 158, 11)));

        var forearmGroup = new Model3DGroup();
        forearmGroup.Children.Add(CreateCylinder(0, 0, 0, 0.16, 0.30, Color.FromRgb(71, 85, 105), rotateX: true));
        forearmGroup.Children.Add(CreateBox(0.8, 0, 0, 1.6, 0.16, 0.16, Color.FromRgb(251, 191, 36)));

        var gripperGroup = new Model3DGroup();
        gripperGroup.Children.Add(CreateCylinder(0, -0.10, 0, 0.14, 0.22, Color.FromRgb(100, 116, 139)));
        gripperGroup.Children.Add(CreateBox(0, -0.22, 0, 0.36, 0.08, 0.18, Color.FromRgb(148, 163, 184)));
        gripperGroup.Children.Add(CreateBox(-0.14, -0.36, 0, 0.06, 0.22, 0.14, Color.FromRgb(226, 232, 240)));
        gripperGroup.Children.Add(CreateBox(0.14, -0.36, 0, 0.06, 0.22, 0.14, Color.FromRgb(226, 232, 240)));

        var gripperTransform = new Transform3DGroup();
        gripperTransform.Children.Add(new RotateTransform3D(_wristYaw));
        gripperTransform.Children.Add(new TranslateTransform3D(1.6, 0, 0));
        gripperGroup.Transform = gripperTransform;
        forearmGroup.Children.Add(gripperGroup);

        var forearmTransform = new Transform3DGroup();
        forearmTransform.Children.Add(new RotateTransform3D(_elbowPitch));
        forearmTransform.Children.Add(new TranslateTransform3D(1.8, 0, 0));
        forearmGroup.Transform = forearmTransform;
        upperArmGroup.Children.Add(forearmGroup);

        var upperArmTransform = new Transform3DGroup();
        upperArmTransform.Children.Add(new RotateTransform3D(_shoulderPitch));
        upperArmTransform.Children.Add(new TranslateTransform3D(0, 1.0, 0));
        upperArmGroup.Transform = upperArmTransform;
        turretGroup.Children.Add(upperArmGroup);

        var turretTransform = new Transform3DGroup();
        turretTransform.Children.Add(new RotateTransform3D(_baseYaw));
        turretTransform.Children.Add(new TranslateTransform3D(0, 0, -2.45));
        turretGroup.Transform = turretTransform;

        robotRoot.Children.Add(turretGroup);
        RobotBaseVisual.Content = robotRoot;
    }

    private void SetPartBodyColor(Color color)
    {
        if (_partBodyModel is not null)
        {
            _partBodyModel.Material = new DiffuseMaterial(new SolidColorBrush(color));
        }
    }

    private void SetRingLightColor(Color color)
    {
        if (_ringLightModel is not null)
        {
            _ringLightModel.Material = new EmissiveMaterial(new SolidColorBrush(color));
        }
    }

    private static GeometryModel3D CreateTopQuad(double cx, double cy, double cz, double sx, double sz, Color fallbackColor)
    {
        var hx = sx / 2.0;
        var hz = sz / 2.0;
        var mesh = new MeshGeometry3D();
        mesh.Positions.Add(new Point3D(cx - hx, cy, cz + hz));
        mesh.Positions.Add(new Point3D(cx + hx, cy, cz + hz));
        mesh.Positions.Add(new Point3D(cx + hx, cy, cz - hz));
        mesh.Positions.Add(new Point3D(cx - hx, cy, cz - hz));

        mesh.TextureCoordinates.Add(new Point(0, 1));
        mesh.TextureCoordinates.Add(new Point(1, 1));
        mesh.TextureCoordinates.Add(new Point(1, 0));
        mesh.TextureCoordinates.Add(new Point(0, 0));

        mesh.TriangleIndices.Add(0);
        mesh.TriangleIndices.Add(1);
        mesh.TriangleIndices.Add(2);
        mesh.TriangleIndices.Add(0);
        mesh.TriangleIndices.Add(2);
        mesh.TriangleIndices.Add(3);

        return new GeometryModel3D(mesh, new DiffuseMaterial(new SolidColorBrush(fallbackColor)));
    }

    private static GeometryModel3D CreateCylinder(double cx, double cy, double cz, double radius, double height, Color color, bool rotateX = false)
    {
        const int segments = 16;
        var mesh = new MeshGeometry3D();
        var hy = height / 2.0;

        for (int i = 0; i <= segments; i++)
        {
            double ang = 2.0 * Math.PI * i / segments;
            double x = Math.Cos(ang) * radius;
            double z = Math.Sin(ang) * radius;
            if (rotateX)
            {
                mesh.Positions.Add(new Point3D(cx + x, cy + z, cz - hy));
                mesh.Positions.Add(new Point3D(cx + x, cy + z, cz + hy));
            }
            else
            {
                mesh.Positions.Add(new Point3D(cx + x, cy - hy, cz + z));
                mesh.Positions.Add(new Point3D(cx + x, cy + hy, cz + z));
            }
        }

        for (int i = 0; i < segments; i++)
        {
            int b0 = i * 2;
            int t0 = b0 + 1;
            int b1 = b0 + 2;
            int t1 = b0 + 3;
            mesh.TriangleIndices.Add(b0);
            mesh.TriangleIndices.Add(b1);
            mesh.TriangleIndices.Add(t1);
            mesh.TriangleIndices.Add(b0);
            mesh.TriangleIndices.Add(t1);
            mesh.TriangleIndices.Add(t0);
        }

        return new GeometryModel3D(mesh, new DiffuseMaterial(new SolidColorBrush(color)));
    }

    private static GeometryModel3D CreateBox(double cx, double cy, double cz, double sx, double sy, double sz, Color color)
    {
        var hx = sx / 2.0;
        var hy = sy / 2.0;
        var hz = sz / 2.0;

        var mesh = new MeshGeometry3D();
        Point3D[] p =
        [
            new(cx - hx, cy - hy, cz + hz), new(cx + hx, cy - hy, cz + hz),
            new(cx + hx, cy + hy, cz + hz), new(cx - hx, cy + hy, cz + hz),
            new(cx - hx, cy - hy, cz - hz), new(cx + hx, cy - hy, cz - hz),
            new(cx + hx, cy + hy, cz - hz), new(cx - hx, cy + hy, cz - hz)
        ];

        int[,] faces =
        {
            {0, 1, 2, 3}, {5, 4, 7, 6}, {4, 0, 3, 7},
            {1, 5, 6, 2}, {3, 2, 6, 7}, {4, 5, 1, 0}
        };

        for (int f = 0; f < 6; f++)
        {
            int idx = mesh.Positions.Count;
            for (int v = 0; v < 4; v++) mesh.Positions.Add(p[faces[f, v]]);
            mesh.TriangleIndices.Add(idx);
            mesh.TriangleIndices.Add(idx + 1);
            mesh.TriangleIndices.Add(idx + 2);
            mesh.TriangleIndices.Add(idx);
            mesh.TriangleIndices.Add(idx + 2);
            mesh.TriangleIndices.Add(idx + 3);
        }

        return new GeometryModel3D(mesh, new DiffuseMaterial(new SolidColorBrush(color)));
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    private static double EaseOut(double t) => 1.0 - Math.Pow(1.0 - t, 3);
}
