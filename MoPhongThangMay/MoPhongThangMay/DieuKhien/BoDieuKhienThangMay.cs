using MoPhongThangMay.MoHinh;
using MoPhongThangMay.LapLich;
using MoPhongThangMay.AmThanh;

namespace MoPhongThangMay.DieuKhien
{
    /// <summary>
    /// Bộ điều khiển trung tâm của hệ thống:
    ///  - nhận lời gọi ở các tầng và giao cho thang có chi phí thấp nhất (điều phối nhóm thang);
    ///  - xử lý khách ra/vào khi cửa mở;
    ///  - chạy vòng lặp mô phỏng và ghi thống kê.
    /// </summary>
    public class BoDieuKhienThangMay
    {
        private static readonly HuongDi[] CacChieuGoi = { HuongDi.Len, HuongDi.Xuong };
        private readonly Random _ngauNhien;

        public BoDieuKhienThangMay(ToaNha toaNha, IThuatToanDieuKhien thuatToan, int? hatGiong = null)
        {
            ToaNha = toaNha ?? throw new ArgumentNullException(nameof(toaNha));
            ThuatToan = thuatToan ?? throw new ArgumentNullException(nameof(thuatToan));
            _ngauNhien = hatGiong.HasValue ? new Random(hatGiong.Value) : new Random();

            foreach (var e in ToaNha.CacThang)
            {
                e.CuaDaMo += XuLyKhiCuaMo;
                e.DoiTrangThai += XuLyDoiTrangThai;
            }
        }

        public event Action<string> CoThongBao;

        public ToaNha ToaNha { get; }

        /// <summary>Bộ phát âm báo cửa thang (để null nếu không dùng âm thanh).</summary>
        public BoPhatAmThanh BoAmThanh { get; set; }
        public IThuatToanDieuKhien ThuatToan { get; set; }
        public ThongKe ThongKe { get; } = new ThongKe();
        public double ThoiGianMoPhong { get; private set; }

        public bool TuSinhKhach { get; set; }
        public double SoKhachMoiPhut { get; set; } = 12;

        // ===================== Vòng lặp mô phỏng =====================

        /// <summary>Tiến mô phỏng thêm dt giây.</summary>
        public void CapNhat(double dt)
        {
            ThoiGianMoPhong += dt;

            if (TuSinhKhach && _ngauNhien.NextDouble() < SoKhachMoiPhut / 60.0 * dt)
                SinhKhachNgauNhien();

            DieuPhoiLoiGoi();

            foreach (var e in ToaNha.CacThang)
                e.CapNhat(dt, ThuatToan);
        }

        // ===================== Tác động từ người dùng =====================

        /// <summary>
        /// Có người bấm nút gọi ở tầng. Nếu truyền tangDen thì dùng đúng tầng đó (người dùng chọn),
        /// nếu để null thì chọn ngẫu nhiên một tầng theo chiều đi.
        /// </summary>
        public HanhKhach GoiThang(int tang, HuongDi huong, int? tangDen = null)
        {
            int den;
            if (tangDen.HasValue)
            {
                den = tangDen.Value;
                if (den < 0 || den >= ToaNha.SoTang || den == tang) return null;
                if ((huong == HuongDi.Len) != (den > tang)) return null; // tầng đến phải cùng chiều với nút bấm
            }
            else if (huong == HuongDi.Len && tang < ToaNha.TangCaoNhat)
                den = _ngauNhien.Next(tang + 1, ToaNha.SoTang);
            else if (huong == HuongDi.Xuong && tang > 0)
                den = _ngauNhien.Next(0, tang);
            else
                return null;

            return SinhKhach(tang, den);
        }

        /// <summary>Bấm nút chọn tầng bên trong cabin của thang thứ chiSoThang.</summary>
        public void BamNutTrongCabin(int chiSoThang, int tang)
        {
            var e = ToaNha.CacThang[chiSoThang];
            if (e.ThemDiemDung(new YeuCau(tang, LoaiYeuCau.TrongCabin)))
                GhiNhatKy($"Thang {e.Ma}: bấm nút trong cabin tới {ToaNha.TenTang(tang)}");
        }

        /// <summary>Sinh một hành khách ngẫu nhiên (ưu tiên đi từ/đến tầng 1 như sảnh chính).</summary>
        public HanhKhach SinhKhachNgauNhien()
        {
            int n = ToaNha.SoTang;
            int tangDi = _ngauNhien.NextDouble() < 0.35 ? 0 : _ngauNhien.Next(n);
            int den;
            if (tangDi != 0 && _ngauNhien.NextDouble() < 0.4)
                den = 0;
            else
                do { den = _ngauNhien.Next(n); } while (den == tangDi);

            return SinhKhach(tangDi, den);
        }

        public HanhKhach SinhKhach(int tangDi, int tangDen)
        {
            if (tangDi == tangDen) return null;

            var p = new HanhKhach(tangDi, tangDen, ThoiGianMoPhong);
            var tang = ToaNha.CacTang[tangDi];
            tang.ThemKhachCho(p);
            GhiNhatKy($"Khách #{p.Ma} chờ ở {ToaNha.TenTang(tangDi)} → {ToaNha.TenTang(tangDen)}");

            // Nếu có thang đang mở cửa tại tầng này và đi cùng chiều thì vào luôn
            var thangDangMo = ToaNha.CacThang.FirstOrDefault(e =>
                e.DangODungTang && e.TangHienTai == tangDi && !e.DaDay &&
                (e.TrangThai == TrangThaiThang.CuaMo || e.TrangThai == TrangThaiThang.DangDongCua) &&
                (e.HuongDi == p.HuongDi || e.HuongDi == HuongDi.KhongCo));

            if (thangDangMo != null && thangDangMo.TrangThai == TrangThaiThang.CuaMo)
            {
                DonKhach(thangDangMo, p);
                thangDangMo.GiuCua();
            }
            else if (thangDangMo != null)
            {
                thangDangMo.MoLaiCua(); // khách sẽ vào khi cửa mở lại
            }
            else
            {
                tang.DatGoi(p.HuongDi, true);
            }

            return p;
        }

        // ===================== Điều phối nhóm thang =====================

        /// <summary>Giao mỗi lời gọi chưa có thang phục vụ cho thang có chi phí ước tính thấp nhất.</summary>
        private void DieuPhoiLoiGoi()
        {
            foreach (var tang in ToaNha.CacTang)
            {
                foreach (var chieu in CacChieuGoi)
                {
                    if (!tang.CoGoi(chieu) || tang.LayThangPhucVu(chieu) != null) continue;

                    var thangTotNhat = ToaNha.CacThang
                        .OrderBy(e => UocTinhChiPhi(e, tang.ChiSoTang, chieu))
                        .First();

                    thangTotNhat.ThemDiemDung(new YeuCau(tang.ChiSoTang, chieu.ThanhLoaiGoiTang()));
                    tang.GanThangPhucVu(chieu, thangTotNhat);
                    GhiNhatKy($"Giao lời gọi {(chieu == HuongDi.Len ? "▲" : "▼")} ở {ToaNha.TenTang(tang.ChiSoTang)} cho thang {thangTotNhat.Ma}");
                }
            }
        }

        /// <summary>
        /// Ước tính thời gian (giây) để thang e tới phục vụ lời gọi (tang, chieuGoi):
        /// quãng đường phải chạy (kể cả vòng đảo chiều) / tốc độ + thời gian các lần dừng đang có.
        /// </summary>
        public double UocTinhChiPhi(ThangMay e, int tang, HuongDi chieuGoi)
        {
            double viTri = e.ViTri;
            double diemDungCaoNhat = e.DiemDung.Count > 0 ? e.DiemDung.Max(s => s.Tang) : viTri;
            double diemDungThapNhat = e.DiemDung.Count > 0 ? e.DiemDung.Min(s => s.Tang) : viTri;
            double quangDuong;

            switch (e.HuongDi)
            {
                case HuongDi.Len:
                    if (chieuGoi == HuongDi.Len && tang >= viTri)
                        quangDuong = tang - viTri;                                   // nằm trên đường đi
                    else if (chieuGoi == HuongDi.Xuong)
                    {
                        double caoNhat = Math.Max(Math.Max(viTri, diemDungCaoNhat), tang);
                        quangDuong = (caoNhat - viTri) + (caoNhat - tang);                   // lên hết rồi quay xuống
                    }
                    else
                    {
                        double caoNhat = Math.Max(viTri, diemDungCaoNhat);
                        double thapNhat = Math.Min(tang, diemDungThapNhat);
                        quangDuong = (caoNhat - viTri) + (caoNhat - thapNhat) + (tang - thapNhat); // lên, xuống, lại lên
                    }
                    break;

                case HuongDi.Xuong:
                    if (chieuGoi == HuongDi.Xuong && tang <= viTri)
                        quangDuong = viTri - tang;
                    else if (chieuGoi == HuongDi.Len)
                    {
                        double thapNhat = Math.Min(Math.Min(viTri, diemDungThapNhat), tang);
                        quangDuong = (viTri - thapNhat) + (tang - thapNhat);
                    }
                    else
                    {
                        double thapNhat = Math.Min(viTri, diemDungThapNhat);
                        double caoNhat = Math.Max(tang, diemDungCaoNhat);
                        quangDuong = (viTri - thapNhat) + (caoNhat - thapNhat) + (caoNhat - tang);
                    }
                    break;

                default:
                    quangDuong = Math.Abs(viTri - tang);
                    break;
            }

            double thoiGianDung = 2 * ThangMay.ThoiGianDongMoCua + ThangMay.ThoiGianGiuCua;
            double chiPhi = quangDuong / e.TocDo + e.DiemDung.Count * thoiGianDung;
            if (e.DaDay) chiPhi += 1000; // tránh giao cho thang đã đầy
            return chiPhi;
        }

        // ===================== Âm báo cửa =====================

        private void XuLyDoiTrangThai(ThangMay e, TrangThaiThang cu, TrangThaiThang moi)
        {
            if (BoAmThanh == null) return;
            if (moi == TrangThaiThang.DangMoCua) BoAmThanh.PhatMoCua();
            else if (moi == TrangThaiThang.DangDongCua) BoAmThanh.PhatDongCua();
        }

        // ===================== Khách ra / vào =====================

        private void XuLyKhiCuaMo(ThangMay e, int chiSoTang)
        {
            var tang = ToaNha.CacTang[chiSoTang];

            // 1. Khách đến nơi bước ra
            foreach (var p in e.ChoKhachRa(chiSoTang))
            {
                p.ThoiDiemDenNoi = ThoiGianMoPhong;
                ThongKe.GhiNhanDenNoi(p);
                GhiNhatKy($"Thang {e.Ma}: khách #{p.Ma} ra ở {ToaNha.TenTang(chiSoTang)} (chờ {p.ThoiGianCho:0.0}s, đi {p.ThoiGianDi:0.0}s)");
            }

            // 2. Xác định chiều thang sẽ phục vụ sau khi rời tầng này
            HuongDi chieuPhucVu = HuongDi.KhongCo;
            if (e.HuongDi != HuongDi.KhongCo &&
                (e.CoDiemDungPhiaTruoc(e.HuongDi, chiSoTang) || tang.DemKhachCho(e.HuongDi) > 0))
            {
                chieuPhucVu = e.HuongDi;
            }
            else
            {
                HuongDi chieuKhac = e.HuongDi == HuongDi.KhongCo
                    ? (tang.DemKhachCho(HuongDi.Len) > 0 ? HuongDi.Len : HuongDi.Xuong)
                    : e.HuongDi.NguocChieu();
                if (tang.DemKhachCho(chieuKhac) > 0) chieuPhucVu = chieuKhac;
            }

            // 3. Đón khách cùng chiều
            if (chieuPhucVu != HuongDi.KhongCo)
            {
                e.HuongDi = chieuPhucVu;
                var dsVao = tang.KhachDangCho.Where(x => x.HuongDi == chieuPhucVu).ToList();
                foreach (var p in dsVao)
                {
                    if (e.DaDay)
                    {
                        GhiNhatKy($"Thang {e.Ma} đã đầy ở {ToaNha.TenTang(chiSoTang)}");
                        break;
                    }
                    DonKhach(e, p);
                }
            }

            // 4. Cập nhật đèn gọi tầng: còn người chờ chiều nào thì giữ đèn chiều đó và điều phối lại
            foreach (var chieu in CacChieuGoi)
            {
                var thangDuocGiao = tang.LayThangPhucVu(chieu);
                bool conNguoiCho = tang.DemKhachCho(chieu) > 0;

                if (thangDuocGiao == e)
                {
                    tang.GanThangPhucVu(chieu, null);
                }
                else if (thangDuocGiao != null && !conNguoiCho)
                {
                    // Thang khác đang tới mà khách đã đi hết → hủy điểm dừng thừa
                    thangDuocGiao.XoaDiemDung(chiSoTang, chieu.ThanhLoaiGoiTang());
                    tang.GanThangPhucVu(chieu, null);
                }

                tang.DatGoi(chieu, conNguoiCho);
            }
        }

        private void DonKhach(ThangMay e, HanhKhach p)
        {
            ToaNha.CacTang[p.TangDi].XoaKhachCho(p);
            p.ThoiDiemVaoThang = ThoiGianMoPhong;
            e.ThemKhach(p);
            e.ThemDiemDung(new YeuCau(p.TangDen, LoaiYeuCau.TrongCabin));
            if (e.HuongDi == HuongDi.KhongCo) e.HuongDi = p.HuongDi;
            ThongKe.GhiNhanVaoThang(p);
            GhiNhatKy($"Thang {e.Ma}: khách #{p.Ma} vào ở {ToaNha.TenTang(p.TangDi)}, bấm {ToaNha.TenTang(p.TangDen)}");
        }

        private void GhiNhatKy(string noiDung)
        {
            CoThongBao?.Invoke($"[{ThoiGianMoPhong,6:0.0}s] {noiDung}");
        }
    }
}
