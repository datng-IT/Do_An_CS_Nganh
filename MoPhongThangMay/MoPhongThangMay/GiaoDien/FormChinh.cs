using System.ComponentModel;
using System.Diagnostics;
using MoPhongThangMay.DieuKhien;
using MoPhongThangMay.MoHinh;
using MoPhongThangMay.LapLich;
using MoPhongThangMay.AmThanh;

namespace MoPhongThangMay.GiaoDien
{
    /// <summary>Cửa sổ chính: vùng mô phỏng bên trái, bảng điều khiển bên phải.</summary>
    [DesignerCategory("Code")]
    public class FormChinh : Form
    {
        private const double BuocToiDa = 0.05; // bước mô phỏng tối đa (giây) để chuyển động ổn định

        private readonly System.Windows.Forms.Timer _boDinhThoi = new System.Windows.Forms.Timer { Interval = 16 };
        private readonly Stopwatch _dongHoBamGio = new Stopwatch();
        private readonly IThuatToanDieuKhien[] _cacThuatToan =
        {
            new ThuatToanFCFS(),
            new ThuatToanSCAN(),
            new ThuatToanLOOK()
        };

        private BoDieuKhienThangMay _boDieuKhien;
        private bool _dangChay;

        private KhungMoPhong _khungMoPhong;
        private NumericUpDown _nudSoTang, _nudSoThang, _nudSucChua, _nudTanSuat;
        private ComboBox _cboThuatToan;
        private Label _lblMoTaThuatToan, _lblTocDo, _lblThongKe;
        private Button _btnChayDung;
        private CheckBox _chkTuSinh;
        private TrackBar _trkTocDo;
        private ListBox _lstNhatKy;
        private CheckBox _chkAmThanh;
        private readonly BoPhatAmThanh _amThanh = new BoPhatAmThanh();

        public FormChinh()
        {
            Text = "Mô phỏng hệ thống điều khiển thang máy – Lập trình hướng đối tượng (C# WinForms)";
            ClientSize = new Size(1240, 800);
            MinimumSize = new Size(1000, 650);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);

            TaoGiaoDien();
            KhoiTaoMoPhong();

            _boDinhThoi.Tick += MoiNhipDongHo;
        }

        // ===================== Dựng giao diện =====================

        private void TaoGiaoDien()
        {
            _khungMoPhong = new KhungMoPhong { Dock = DockStyle.Fill };
            var bangBen = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 320,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(6),
                BackColor = Color.FromArgb(245, 246, 248)
            };
            Controls.Add(_khungMoPhong);
            Controls.Add(bangBen);
            _khungMoPhong.BringToFront();

            // --- Cấu hình tòa nhà ---
            var grpCauHinh = TaoNhom("Cấu hình tòa nhà", 148);
            _nudSoTang = ThemOSo(grpCauHinh, "Số tầng:", 24, 4, 20, 10);
            _nudSoThang = ThemOSo(grpCauHinh, "Số thang máy:", 54, 1, 4, 2);
            _nudSucChua = ThemOSo(grpCauHinh, "Sức chứa mỗi thang:", 84, 1, 20, 8);
            var btnKhoiTao = new Button { Text = "Khởi tạo lại", Location = new Point(12, 114), Size = new Size(274, 26) };
            btnKhoiTao.Click += (s, e) => KhoiTaoMoPhong();
            grpCauHinh.Controls.Add(btnKhoiTao);
            bangBen.Controls.Add(grpCauHinh);

            // --- Thuật toán ---
            var grpThuatToan = TaoNhom("Thuật toán điều khiển", 128);
            _lblMoTaThuatToan = new Label { Location = new Point(12, 56), Size = new Size(274, 64), ForeColor = Color.DimGray };
            _cboThuatToan = new ComboBox { Location = new Point(12, 24), Width = 274, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboThuatToan.Items.AddRange(_cacThuatToan);
            _cboThuatToan.SelectedIndexChanged += KhiDoiThuatToan;
            _cboThuatToan.SelectedIndex = 2; // mặc định LOOK
            grpThuatToan.Controls.Add(_cboThuatToan);
            grpThuatToan.Controls.Add(_lblMoTaThuatToan);
            bangBen.Controls.Add(grpThuatToan);

            // --- Điều khiển mô phỏng ---
            var grpChay = TaoNhom("Điều khiển mô phỏng", 262);
            _btnChayDung = new Button { Text = "▶ Bắt đầu", Location = new Point(12, 24), Size = new Size(134, 30) };
            _btnChayDung.Click += (s, e) => BatTatChay();
            var btnThemKhach = new Button { Text = "+1 hành khách", Location = new Point(152, 24), Size = new Size(134, 30) };
            btnThemKhach.Click += (s, e) => { _boDieuKhien.SinhKhachNgauNhien(); _khungMoPhong.Invalidate(); };
            var btnCaoDiem = new Button { Text = "+10 hành khách (giờ cao điểm)", Location = new Point(12, 60), Size = new Size(274, 28) };
            btnCaoDiem.Click += (s, e) =>
            {
                for (int i = 0; i < 10; i++) _boDieuKhien.SinhKhachNgauNhien();
                _khungMoPhong.Invalidate();
            };

            _chkTuSinh = new CheckBox { Text = "Tự động sinh hành khách", Location = new Point(12, 96), AutoSize = true };
            _chkTuSinh.CheckedChanged += (s, e) => _boDieuKhien.TuSinhKhach = _chkTuSinh.Checked;

            var lblTanSuat = new Label { Text = "Tần suất (người/phút):", Location = new Point(12, 127), AutoSize = true };
            _nudTanSuat = new NumericUpDown { Location = new Point(176, 124), Width = 110, Minimum = 1, Maximum = 120, Value = 12 };
            _nudTanSuat.ValueChanged += (s, e) => _boDieuKhien.SoKhachMoiPhut = (double)_nudTanSuat.Value;

            _lblTocDo = new Label { Text = "Tốc độ mô phỏng: x1", Location = new Point(12, 160), AutoSize = true };
            _trkTocDo = new TrackBar { Location = new Point(8, 180), Width = 282, Minimum = 1, Maximum = 10, Value = 1, TickFrequency = 1 };
            _trkTocDo.ValueChanged += (s, e) => _lblTocDo.Text = $"Tốc độ mô phỏng: x{_trkTocDo.Value}";

            _chkAmThanh = new CheckBox { Text = "Bật âm thanh đóng/mở cửa thang", Location = new Point(12, 232), AutoSize = true, Checked = true };
            _chkAmThanh.CheckedChanged += (s, e) => _amThanh.Bat = _chkAmThanh.Checked;

            grpChay.Controls.AddRange(new Control[] { _btnChayDung, btnThemKhach, btnCaoDiem, _chkTuSinh, lblTanSuat, _nudTanSuat, _lblTocDo, _trkTocDo, _chkAmThanh });
            bangBen.Controls.Add(grpChay);

            // --- Thống kê ---
            var grpThongKe = TaoNhom("Thống kê", 170);
            _lblThongKe = new Label { Location = new Point(12, 22), Size = new Size(274, 140), Font = new Font("Consolas", 9f) };
            grpThongKe.Controls.Add(_lblThongKe);
            bangBen.Controls.Add(grpThongKe);

            // --- Nhật ký ---
            var grpNhatKy = TaoNhom("Nhật ký hoạt động", 260);
            _lstNhatKy = new ListBox { Dock = DockStyle.Fill, HorizontalScrollbar = true, IntegralHeight = false };
            grpNhatKy.Controls.Add(_lstNhatKy);
            bangBen.Controls.Add(grpNhatKy);
        }

        private static GroupBox TaoNhom(string chu, int chieuCao)
        {
            return new GroupBox { Text = chu, Width = 298, Height = chieuCao, Margin = new Padding(3, 3, 3, 8) };
        }

        private static NumericUpDown ThemOSo(GroupBox nhom, string nhan, int y, int nhoNhat, int lonNhat, int giaTri)
        {
            nhom.Controls.Add(new Label { Text = nhan, Location = new Point(12, y + 3), AutoSize = true });
            var o = new NumericUpDown { Location = new Point(176, y), Width = 110, Minimum = nhoNhat, Maximum = lonNhat, Value = giaTri };
            nhom.Controls.Add(o);
            return o;
        }

        // ===================== Khởi tạo & điều khiển =====================

        private void KhoiTaoMoPhong()
        {
            var toaNha = new ToaNha((int)_nudSoTang.Value, (int)_nudSoThang.Value, (int)_nudSucChua.Value);
            _boDieuKhien = new BoDieuKhienThangMay(toaNha, (IThuatToanDieuKhien)_cboThuatToan.SelectedItem)
            {
                TuSinhKhach = _chkTuSinh.Checked,
                SoKhachMoiPhut = (double)_nudTanSuat.Value,
                BoAmThanh = _amThanh
            };
            _boDieuKhien.CoThongBao += ThemNhatKy;
            _khungMoPhong.BoDieuKhien = _boDieuKhien;

            _lstNhatKy.Items.Clear();
            ThemNhatKy($"Khởi tạo: {toaNha.SoTang} tầng, {toaNha.CacThang.Count} thang, " +
                      $"sức chứa {_nudSucChua.Value}, thuật toán {_boDieuKhien.ThuatToan.Ten}.");

            CapNhatThongKe();
            _khungMoPhong.Invalidate();
        }

        private void KhiDoiThuatToan(object nguonGui, EventArgs e)
        {
            var thuatToan = (IThuatToanDieuKhien)_cboThuatToan.SelectedItem;
            _lblMoTaThuatToan.Text = thuatToan.MoTa;
            if (_boDieuKhien == null) return;

            _boDieuKhien.ThuatToan = thuatToan;
            ThemNhatKy($"Đổi thuật toán sang {thuatToan.Ten} (nên bấm \"Khởi tạo lại\" để so sánh công bằng).");
            _khungMoPhong.Invalidate();
        }

        private void BatTatChay()
        {
            _dangChay = !_dangChay;
            if (_dangChay)
            {
                _dongHoBamGio.Restart();
                _boDinhThoi.Start();
                _btnChayDung.Text = "⏸ Tạm dừng";
            }
            else
            {
                _boDinhThoi.Stop();
                _btnChayDung.Text = "▶ Tiếp tục";
            }
        }

        private void MoiNhipDongHo(object nguonGui, EventArgs e)
        {
            double dtThuc = Math.Min(_dongHoBamGio.Elapsed.TotalSeconds, 0.1);
            _dongHoBamGio.Restart();

            // Chia nhỏ bước thời gian để thang không "nhảy" qua tầng khi tăng tốc độ
            double dtMoPhong = dtThuc * _trkTocDo.Value;
            while (dtMoPhong > 1e-9)
            {
                double buoc = Math.Min(BuocToiDa, dtMoPhong);
                _boDieuKhien.CapNhat(buoc);
                dtMoPhong -= buoc;
            }

            CapNhatThongKe();
            _khungMoPhong.Invalidate();
        }

        private void CapNhatThongKe()
        {
            var s = _boDieuKhien.ThongKe;
            var b = _boDieuKhien.ToaNha;
            double quangDuong = b.CacThang.Sum(x => x.TongQuangDuong);
            int dsDiemDung = b.CacThang.Sum(x => x.SoLanDung);

            _lblThongKe.Text =
                $"Thời gian     : {_boDieuKhien.ThoiGianMoPhong:0.0} s\n" +
                $"Đang chờ      : {b.SoKhachDangCho} người\n" +
                $"Đã đón        : {s.SoKhachDaDon} người\n" +
                $"Đã đến nơi    : {s.SoKhachDaDen} người\n" +
                $"Chờ TB / max  : {s.ThoiGianChoTB:0.0} / {s.ThoiGianChoLonNhat:0.0} s\n" +
                $"Đi trong thang: {s.ThoiGianDiTB:0.0} s (TB)\n" +
                $"Quãng đường   : {quangDuong:0.0} tầng\n" +
                $"Số lần dừng   : {dsDiemDung}";
        }

        private void ThemNhatKy(string noiDung)
        {
            _lstNhatKy.Items.Insert(0, noiDung);
            while (_lstNhatKy.Items.Count > 500)
                _lstNhatKy.Items.RemoveAt(_lstNhatKy.Items.Count - 1);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _boDinhThoi.Stop();
            _amThanh.Dispose();
            base.OnFormClosing(e);
        }
    }
}
