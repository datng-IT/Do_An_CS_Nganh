using System.ComponentModel;
using System.Drawing.Drawing2D;
using MoPhongThangMay.DieuKhien;
using MoPhongThangMay.MoHinh;

namespace MoPhongThangMay.GiaoDien
{
    /// <summary>
    /// Vùng vẽ mô phỏng: các tầng, nút gọi, người chờ, giếng thang và cabin.
    /// Bấm ▲/▼ để gọi thang; bấm vào giếng thang ở một tầng = bấm nút tầng đó trong cabin.
    /// </summary>
    [DesignerCategory("Code")]
    public class KhungMoPhong : Panel
    {
        private const int LeTren = 90;
        private const int LeDuoi = 15;
        private const int LeTrai = 10;
        private const int RongNhan = 64;
        private const int RongNut = 40;
        private const int RongVungCho = 160;
        private const int RongGieng = 96;
        private const int KhoangCachGieng = 22;

        private readonly Font _phongChu = new Font("Segoe UI", 9f);
        private readonly Font _phongChuDam = new Font("Segoe UI", 9f, FontStyle.Bold);
        private readonly Font _phongChuTieuDe = new Font("Segoe UI", 12f, FontStyle.Bold);

        private static readonly Color MauLen = Color.SeaGreen;
        private static readonly Color MauXuong = Color.RoyalBlue;
        private static readonly Color MauDenGoi = Color.Orange;

        public KhungMoPhong()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public BoDieuKhienThangMay BoDieuKhien { get; set; }

        // ===================== Hình học =====================

        private int SoTang => BoDieuKhien.ToaNha.SoTang;

        private float ChieuCaoTang =>
            Math.Max(12f, (ClientSize.Height - LeTren - LeDuoi) / (float)SoTang);

        /// <summary>Tọa độ y mép trên của "hàng" ứng với mức tầng (có thể là số thực).</summary>
        private float ToaDoHang(double muc) => LeTren + (float)((SoTang - 1 - muc) * ChieuCaoTang);

        private static int XNut => LeTrai + RongNhan;
        private static int XVungCho => XNut + RongNut;
        private static int XGieng(int chiSo) => XVungCho + RongVungCho + 10 + chiSo * (RongGieng + KhoangCachGieng);

        // ===================== Vẽ =====================

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (BoDieuKhien == null) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var b = BoDieuKhien.ToaNha;
            float fh = ChieuCaoTang;
            int n = b.SoTang;
            int mepPhai = XGieng(b.CacThang.Count) - KhoangCachGieng + 6;

            g.DrawString($"Thuật toán: {BoDieuKhien.ThuatToan.Ten}     Thời gian: {BoDieuKhien.ThoiGianMoPhong:0.0} s",
                _phongChuTieuDe, Brushes.Black, LeTrai, 6);
            g.DrawString("Bấm ▲/▼ để gọi thang  •  Bấm vào giếng thang ở một tầng = bấm nút tầng đó trong cabin",
                _phongChu, Brushes.DimGray, LeTrai, 32);

            // Các tầng
            using (var coVeHang = new SolidBrush(Color.FromArgb(248, 249, 252)))
            {
                for (int i = 0; i < n; i++)
                {
                    float y = ToaDoHang(i);
                    if (i % 2 == 0) g.FillRectangle(coVeHang, LeTrai, y, mepPhai - LeTrai, fh);
                    g.DrawLine(Pens.Gainsboro, LeTrai, y + fh, mepPhai, y + fh);

                    var kichThuocNhan = g.MeasureString(ToaNha.TenTang(i), _phongChuDam);
                    g.DrawString(ToaNha.TenTang(i), _phongChuDam, Brushes.Black, LeTrai + 2, y + (fh - kichThuocNhan.Height) / 2);

                    VeNutGoi(g, b.CacTang[i], y, fh, n);
                    VeKhachCho(g, b.CacTang[i], y, fh);
                }
            }

            for (int i = 0; i < b.CacThang.Count; i++)
                VeGiengThang(g, b.CacThang[i], i, fh, n);
        }

        private void VeNutGoi(Graphics g, Tang tang, float y, float fh, int n)
        {
            float s = Math.Min(14f, fh / 2 - 3);
            if (s < 4) return;
            float cx = XNut + RongNut / 2f;

            if (tang.ChiSoTang < n - 1)
                VeTamGiac(g, cx, y + fh * 0.28f, s, true, tang.DenGoiLen);
            if (tang.ChiSoTang > 0)
                VeTamGiac(g, cx, y + fh * 0.72f, s, false, tang.DenGoiXuong);
        }

        private static void VeTamGiac(Graphics g, float cx, float cy, float s, bool huongLen, bool sang)
        {
            float h = s / 2;
            PointF[] pts = huongLen
                ? new[] { new PointF(cx, cy - h), new PointF(cx - h, cy + h), new PointF(cx + h, cy + h) }
                : new[] { new PointF(cx, cy + h), new PointF(cx - h, cy - h), new PointF(cx + h, cy - h) };

            using (var coVe = new SolidBrush(sang ? MauDenGoi : Color.FromArgb(225, 225, 225)))
                g.FillPolygon(coVe, pts);
            g.DrawPolygon(sang ? Pens.DarkOrange : Pens.Gray, pts);
        }

        private void VeKhachCho(Graphics g, Tang tang, float y, float fh)
        {
            var dsCho = tang.KhachDangCho;
            if (dsCho.Count == 0) return;

            float r = Math.Min(12f, fh * 0.5f);
            float cy = y + fh / 2;
            int soHienToiDa = Math.Max(1, (int)((RongVungCho - 34) / (r + 3)));

            for (int i = 0; i < dsCho.Count && i < soHienToiDa; i++)
            {
                float x = XVungCho + 4 + i * (r + 3);
                using (var coVe = new SolidBrush(dsCho[i].HuongDi == HuongDi.Len ? MauLen : MauXuong))
                    g.FillEllipse(coVe, x, cy - r / 2, r, r);
            }

            if (dsCho.Count > soHienToiDa)
                g.DrawString($"+{dsCho.Count - soHienToiDa}", _phongChu, Brushes.Black, XVungCho + 4 + soHienToiDa * (r + 3), cy - 8);
        }

        private void VeGiengThang(Graphics g, ThangMay thang, int chiSo, float fh, int n)
        {
            float x = XGieng(chiSo);
            float caoNhat = LeTren;

            // Giếng thang
            using (var coVeGieng = new SolidBrush(Color.FromArgb(236, 238, 242)))
                g.FillRectangle(coVeGieng, x, caoNhat, RongGieng, n * fh);
            g.DrawRectangle(Pens.Silver, x, caoNhat, RongGieng, n * fh);

            // Tiêu đề: tên thang, chiều, trạng thái
            string muiTen = thang.HuongDi == HuongDi.Len ? "▲" : thang.HuongDi == HuongDi.Xuong ? "▼" : "■";
            g.DrawString($"Thang {thang.Ma}  {muiTen}", _phongChuDam, Brushes.Black, x, caoNhat - 40);
            g.DrawString(TenTrangThai(thang.TrangThai), _phongChu, Brushes.DimGray, x, caoNhat - 21);

            // Các điểm dừng đã đăng ký: đỏ = trong cabin, cam = lời gọi ngoài tầng
            foreach (var diem in thang.DiemDung)
            {
                float sy = ToaDoHang(diem.Tang) + fh / 2;
                float sx = diem.Loai == LoaiYeuCau.TrongCabin ? x + RongGieng - 10 : x + 3;
                using (var coVe = new SolidBrush(diem.Loai == LoaiYeuCau.TrongCabin ? Color.Crimson : MauDenGoi))
                    g.FillEllipse(coVe, sx, sy - 3.5f, 7, 7);
            }

            // Cabin
            var cabin = new RectangleF(x + 12, ToaDoHang(thang.ViTri) + 2, RongGieng - 24, fh - 4);
            g.FillRectangle(Brushes.LightYellow, cabin);

            // Hai cánh cửa trượt
            float rongCanhCua = cabin.Width / 2 * (1 - (float)thang.DoMoCua);
            using (var coVeCua = new SolidBrush(Color.SteelBlue))
            {
                g.FillRectangle(coVeCua, cabin.X, cabin.Y, rongCanhCua, cabin.Height);
                g.FillRectangle(coVeCua, cabin.Right - rongCanhCua, cabin.Y, rongCanhCua, cabin.Height);
            }
            if (rongCanhCua > 1) g.DrawLine(Pens.LightSteelBlue, cabin.X + cabin.Width / 2, cabin.Y, cabin.X + cabin.Width / 2, cabin.Bottom);
            g.DrawRectangle(Pens.DimGray, cabin.X, cabin.Y, cabin.Width, cabin.Height);

            // Số người trong cabin
            string taiTrong = $"{thang.KhachTrongThang.Count}/{thang.SucChua}";
            var kichThuoc = g.MeasureString(taiTrong, _phongChuDam);
            var coVeChu = thang.DoMoCua < 0.5 ? Brushes.White : Brushes.Black;
            if (cabin.Height >= kichThuoc.Height)
                g.DrawString(taiTrong, _phongChuDam, coVeChu, cabin.X + (cabin.Width - kichThuoc.Width) / 2, cabin.Y + (cabin.Height - kichThuoc.Height) / 2);
        }

        private static string TenTrangThai(TrangThaiThang trangThai)
        {
            switch (trangThai)
            {
                case TrangThaiThang.DungYen: return "Đứng yên";
                case TrangThaiThang.DangChay: return "Đang chạy";
                case TrangThaiThang.DangMoCua: return "Đang mở cửa";
                case TrangThaiThang.CuaMo: return "Mở cửa";
                case TrangThaiThang.DangDongCua: return "Đang đóng cửa";
                default: return trangThai.ToString();
            }
        }

        // ===================== Tương tác chuột =====================

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (BoDieuKhien == null) return;

            int n = SoTang;
            float fh = ChieuCaoTang;
            if (e.Y < LeTren || e.Y >= LeTren + n * fh) return;

            int hang = (int)((e.Y - LeTren) / fh);
            int tang = n - 1 - hang;
            if (tang < 0 || tang >= n) return;
            float yTrongHang = e.Y - LeTren - hang * fh;

            // Nút gọi ở tầng
            if (e.X >= XNut && e.X < XNut + RongNut)
            {
                var chieu = yTrongHang < fh / 2 ? HuongDi.Len : HuongDi.Xuong;
                if (tang == n - 1) chieu = HuongDi.Xuong; // tầng trên cùng chỉ có nút xuống
                if (tang == 0) chieu = HuongDi.Len;       // tầng dưới cùng chỉ có nút lên
                HienMenuChonDiemDen(tang, chieu, e.Location);
                return;
            }

            // Nút trong cabin (bấm vào giếng thang)
            for (int i = 0; i < BoDieuKhien.ToaNha.CacThang.Count; i++)
            {
                if (e.X >= XGieng(i) && e.X < XGieng(i) + RongGieng)
                {
                    BoDieuKhien.BamNutTrongCabin(i, tang);
                    Invalidate();
                    return;
                }
            }
        }

        /// <summary>Hiện menu các tầng đến hợp lệ để người dùng chọn điểm đến cho hành khách vừa gọi thang.</summary>
        private void HienMenuChonDiemDen(int tangGoi, HuongDi chieu, Point viTri)
        {
            var toaNha = BoDieuKhien.ToaNha;
            var menu = new ContextMenuStrip();
            menu.Items.Add(new ToolStripLabel($"Hành khách ở {ToaNha.TenTang(tangGoi)} muốn đến:") { Font = _phongChuDam });
            menu.Items.Add(new ToolStripSeparator());

            int tu = chieu == HuongDi.Len ? tangGoi + 1 : 0;
            int den = chieu == HuongDi.Len ? toaNha.SoTang - 1 : tangGoi - 1;
            for (int t = den; t >= tu; t--)
            {
                int tangDen = t;
                menu.Items.Add(ToaNha.TenTang(tangDen), null, (s, ev) =>
                {
                    BoDieuKhien.GoiThang(tangGoi, chieu, tangDen);
                    Invalidate();
                });
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Ngẫu nhiên", null, (s, ev) =>
            {
                BoDieuKhien.GoiThang(tangGoi, chieu);
                Invalidate();
            });
            menu.Closed += (s, ev) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(this, viTri);
        }

        protected override void Dispose(bool dangHuy)
        {
            if (dangHuy)
            {
                _phongChu.Dispose();
                _phongChuDam.Dispose();
                _phongChuTieuDe.Dispose();
            }
            base.Dispose(dangHuy);
        }
    }
}
