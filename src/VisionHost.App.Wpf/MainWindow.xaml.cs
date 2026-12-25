using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VisionHost.Core;
using VisionHost.Hikvision;

namespace VisionHost.App.Wpf;

public partial class MainWindow : Window
{
    private ICameraDevice? _current;
    private WriteableBitmap? _bitmap;

    private sealed record CameraItem(int CameraId, string DisplayName)
    {
        public override string ToString() => DisplayName;
    }

    public MainWindow()
    {
        InitializeComponent();
        CoreModule.EnsureInitialized();
        HikModule.EnsureInitialized();
        LoadMockCameras();
    }

    private void LoadMockCameras()
    {
        // MVP：默认挂一个 Mock 相机，无硬件即可看画面。
        // 真实相机：调用 HikModule.EnumerateSerials() 后逐台 Create 加入列表。
        CameraList.Items.Add(new CameraItem(0, "MockCam (模拟)"));
        CameraList.SelectedIndex = 0;
    }

    private ICameraDevice? GetSelectedCamera()
    {
        if (CameraList.SelectedItem is not CameraItem item) return null;
        if (_current?.CameraId != item.CameraId)
        {
            _current?.Dispose();
            _current = CameraFactory.Create(new CameraDescriptor
            {
                CameraId = item.CameraId,
                CameraName = item.CameraId == 0 ? "MockCam" : $"CAM{item.CameraId}",
                Brand = item.CameraId == 0 ? CameraBrand.Mock : CameraBrand.Hik,
                SerialNumber = $"SN-{item.CameraId:D3}",
            });
            _current.OnFrameReceived += OnFrame;
            _current.OnError += (id, msg) => Dispatcher.Invoke(() => StatusText.Text = $"错误: {msg}");
        }
        return _current;
    }

    private void CameraList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // 切换相机：释放旧相机，下次 GetSelectedCamera 会按新 CameraId 重建
        _current?.Dispose();
        _current = null;
        StatusText.Text = "未连接";
    }

    private void StartBtn_Click(object sender, RoutedEventArgs e)
    {
        var cam = GetSelectedCamera();
        if (cam == null) return;
        cam.Open();
        cam.SetExposureTime(5000);
        cam.SetGain(5.0);
        cam.SetTriggerMode(CameraTriggerMode.Off);
        if (cam.StartGrabbing())
            StatusText.Text = $"采集启动: {cam.CameraName}";
        else
            StatusText.Text = "启动失败";
    }

    private void StopBtn_Click(object sender, RoutedEventArgs e)
    {
        _current?.StopGrabbing();
        StatusText.Text = "已停止";
    }

    private void ApplyBtn_Click(object sender, RoutedEventArgs e)
    {
        var cam = GetSelectedCamera();
        if (cam == null) return;

        if (double.TryParse(ExposureBox.Text, out var exp)) cam.SetExposureTime(exp);
        if (double.TryParse(GainBox.Text, out var gain)) cam.SetGain(gain);
        cam.SetTriggerMode(TriggerBox.SelectedIndex switch
        {
            1 => CameraTriggerMode.Software,
            2 => CameraTriggerMode.Hardware,
            _ => CameraTriggerMode.Off,
        });
        StatusText.Text = "参数已应用";
    }

    private void OnFrame(int cameraId, CameraFrame frame)
    {
        // 回调在 SDK/模拟线程，切回 UI 线程刷新
        Dispatcher.Invoke(() => Render(frame));
    }

    private void Render(CameraFrame frame)
    {
        if (_bitmap == null || _bitmap.PixelWidth != frame.Width || _bitmap.PixelHeight != frame.Height)
        {
            _bitmap = new WriteableBitmap(frame.Width, frame.Height, 96, 96, PixelFormats.Gray8, null);
            FrameImage.Source = _bitmap;
        }

        _bitmap.WritePixels(
            new System.Windows.Int32Rect(0, 0, frame.Width, frame.Height),
            frame.Data,
            frame.Width,
            0);
    }
}
