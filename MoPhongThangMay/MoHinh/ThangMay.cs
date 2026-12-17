using MoPhongThangMay.LapLich;

namespace MoPhongThangMay.MoHinh
{
    /// <summary>
    /// Một cabin thang máy. Hoạt động theo máy trạng thái:
    /// DungYen → DangChay → DangMoCua → CuaMo → DangDongCua → DungYen.
    /// Việc chọn tầng đến và quyết định dừng được giao cho IThuatToanDieuKhien (Strategy pattern).
    /// </summary>
    public class ThangMay
    {
        public const double ThoiGianDongMoCua = 1.0;  // giây để mở / đóng cửa
        public const double ThoiGianGiuCua = 2.0;     // giây giữ cửa mở
        private const double SaiSo = 1e-6;

        private readonly List<YeuCau> _diemDung = new List<YeuCau>();
        private readonly List<HanhKhach> _khach = new List<HanhKhach>();
        private double _demGiuCua;

        public ThangMay(int ma, int soTang, int sucChua, double tocDo = 1.0, int tangBatDau = 0)
        {
            Ma = ma;
            SoTang = soTang;
            SucChua = sucChua;
            TocDo = tocDo;
            ViTri = Math.Clamp(tangBatDau, 0, soTang - 1);   // giữ trong khoảng tầng hợp lệ
        }

        /// <summary>Sự kiện phát ra khi cửa vừa mở hẳn ở một tầng (để bộ điều khiển cho khách ra/vào).</summary>
        public event Action<ThangMay, int> CuaDaMo;

        public int Ma { get; }
        public int SoTang { get; }
        public int SucChua { get; }
        public double TocDo { get; }  // tầng / giây

        /// <summary>Vị trí theo đơn vị tầng (số thực, ví dụ 2.5 là giữa tầng 3 và tầng 4).</summary>
        public double ViTri { get; private set; }
        public HuongDi HuongDi { get; set; } = HuongDi.KhongCo;
        private TrangThaiThang _trangThai = TrangThaiThang.DungYen;

        /// <summary>Phát ra mỗi khi trạng thái đổi: (thang, trạng thái cũ, trạng thái mới).</summary>
        public event Action<ThangMay, TrangThaiThang, TrangThaiThang> DoiTrangThai;

        public TrangThaiThang TrangThai
        {
            get => _trangThai;
            private set
            {
                if (_trangThai == value) return;
                var cu = _trangThai;
                _trangThai = value;
                DoiTrangThai?.Invoke(this, cu, value);
            }
        }

        /// <summary>Độ mở cửa: 0 = đóng hẳn, 1 = mở hẳn.</summary>
        public double DoMoCua { get; private set; }

        public double TongQuangDuong { get; private set; }
        public int SoLanDung { get; private set; }

        public IReadOnlyList<YeuCau> DiemDung => _diemDung;
        public IReadOnlyList<HanhKhach> KhachTrongThang => _khach;

        public bool DaDay => _khach.Count >= SucChua;
        public int TangHienTai => (int)Math.Round(ViTri);
        public bool DangODungTang => Math.Abs(ViTri - Math.Round(ViTri)) < SaiSo;
        public int TangCaoNhat => SoTang - 1;

        /// <summary>
        /// Các điểm dừng có hiệu lực. Khi thang đầy thì bỏ qua lời gọi ngoài tầng
        /// (dừng lại cũng không đón được ai), chỉ giữ yêu cầu trong cabin.
        /// </summary>
        public IEnumerable<YeuCau> DiemDungHieuLuc =>
            DaDay ? _diemDung.Where(s => s.Loai == LoaiYeuCau.TrongCabin) : _diemDung;

        // ===================== Quản lý điểm dừng =====================

        public bool ThemDiemDung(YeuCau yeuCau)
        {
            if (yeuCau.Tang < 0 || yeuCau.Tang > TangCaoNhat) return false;
            if (_diemDung.Any(s => s.Tang == yeuCau.Tang && s.Loai == yeuCau.Loai)) return false;
            _diemDung.Add(yeuCau);
            return true;
        }

        public void XoaDiemDung(int tang, LoaiYeuCau loai)
        {
            _diemDung.RemoveAll(s => s.Tang == tang && s.Loai == loai);
        }

        public bool CoDiemDungTai(int tang) => DiemDungHieuLuc.Any(s => s.Tang == tang);

        public bool CoDiemDungPhiaTruoc(HuongDi huong, double tuViTri)
        {
            switch (huong)
            {
                case HuongDi.Len: return DiemDungHieuLuc.Any(s => s.Tang > tuViTri + SaiSo);
                case HuongDi.Xuong: return DiemDungHieuLuc.Any(s => s.Tang < tuViTri - SaiSo);
                default: return false;
            }
        }

        // ===================== Quản lý hành khách =====================

        public void ThemKhach(HanhKhach p) => _khach.Add(p);

        public List<HanhKhach> ChoKhachRa(int tang)
        {
            var dsRa = _khach.Where(p => p.TangDen == tang).ToList();
            foreach (var p in dsRa) _khach.Remove(p);
            return dsRa;
        }

        // ===================== Điều khiển cửa =====================

        /// <summary>Giữ cửa mở thêm (khi có khách mới bước vào).</summary>
        public void GiuCua()
        {
            if (TrangThai == TrangThaiThang.CuaMo) _demGiuCua = ThoiGianGiuCua;
        }

        /// <summary>Mở lại cửa khi đang đóng (giống bấm nút mở cửa / cảm biến cửa).</summary>
        public void MoLaiCua()
        {
            if (TrangThai == TrangThaiThang.DangDongCua) TrangThai = TrangThaiThang.DangMoCua;
        }

        // ===================== Vòng lặp mô phỏng =====================

        /// <summary>Cập nhật trạng thái thang sau khoảng thời gian dt (giây).</summary>
        public void CapNhat(double dt, IThuatToanDieuKhien thuatToan)
        {
            switch (TrangThai)
            {
                case TrangThaiThang.DungYen:
                    CapNhatKhiDungYen(thuatToan);
                    break;

                case TrangThaiThang.DangChay:
                    CapNhatKhiDangChay(dt, thuatToan);
                    break;

                case TrangThaiThang.DangMoCua:
                    DoMoCua += dt / ThoiGianDongMoCua;
                    if (DoMoCua >= 1)
                    {
                        DoMoCua = 1;
                        TrangThai = TrangThaiThang.CuaMo;
                        _demGiuCua = ThoiGianGiuCua;
                        SoLanDung++;
                        // Các yêu cầu tại tầng này đã được phục vụ
                        _diemDung.RemoveAll(s => s.Tang == TangHienTai);
                        CuaDaMo?.Invoke(this, TangHienTai);
                    }
                    break;

                case TrangThaiThang.CuaMo:
                    _demGiuCua -= dt;
                    if (_demGiuCua <= 0) TrangThai = TrangThaiThang.DangDongCua;
                    break;

                case TrangThaiThang.DangDongCua:
                    DoMoCua -= dt / ThoiGianDongMoCua;
                    if (DoMoCua <= 0)
                    {
                        DoMoCua = 0;
                        TrangThai = TrangThaiThang.DungYen;
                    }
                    break;
            }
        }

        private void CapNhatKhiDungYen(IThuatToanDieuKhien thuatToan)
        {
            int? tangDich = thuatToan.ChonTangDich(this);
            if (tangDich == null)
            {
                HuongDi = HuongDi.KhongCo;
                return;
            }

            int t = tangDich.Value;
            if (t == TangHienTai)
            {
                // Có yêu cầu ngay tại tầng hiện tại → mở cửa
                if (CoDiemDungTai(t)) TrangThai = TrangThaiThang.DangMoCua;
                return;
            }

            HuongDi = t > ViTri ? HuongDi.Len : HuongDi.Xuong;
            TrangThai = TrangThaiThang.DangChay;
        }

        private void CapNhatKhiDangChay(double dt, IThuatToanDieuKhien thuatToan)
        {
            double buoc = TocDo * dt;
            int tangKe;

            if (HuongDi == HuongDi.Len)
            {
                tangKe = (int)Math.Floor(ViTri + SaiSo) + 1;   // tầng kế tiếp phía trên
                if (tangKe > TangCaoNhat) { ViTri = TangCaoNhat; TrangThai = TrangThaiThang.DungYen; return; }
                if (ViTri + buoc < tangKe - SaiSo) { ViTri += buoc; TongQuangDuong += buoc; return; }
            }
            else if (HuongDi == HuongDi.Xuong)
            {
                tangKe = (int)Math.Ceiling(ViTri - SaiSo) - 1; // tầng kế tiếp phía dưới
                if (tangKe < 0) { ViTri = 0; TrangThai = TrangThaiThang.DungYen; return; }
                if (ViTri - buoc > tangKe + SaiSo) { ViTri -= buoc; TongQuangDuong += buoc; return; }
            }
            else
            {
                TrangThai = TrangThaiThang.DungYen;
                return;
            }

            // Đã tới đúng tầng "tangKe"
            TongQuangDuong += Math.Abs(tangKe - ViTri);
            ViTri = tangKe;

            if (thuatToan.CoDungTai(this, tangKe))
                TrangThai = TrangThaiThang.DangMoCua;
            else if (tangKe == 0 || tangKe == TangCaoNhat)
                TrangThai = TrangThaiThang.DungYen; // chạm đầu/cuối giếng thang → dừng để chọn lại hướng
        }
    }
}
