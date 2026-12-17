using MoPhongThangMay.MoHinh;

namespace MoPhongThangMay.LapLich
{
    /// <summary>
    /// SCAN (thuật toán "thang máy" kinh điển): thang chạy hết một chiều tới tầng đầu/cuối
    /// rồi mới đảo chiều; trên đường đi dừng ở các tầng có yêu cầu cùng chiều.
    /// </summary>
    public class ThuatToanSCAN : ThuatToanCoSo
    {
        public override string Ten => "SCAN";

        public override string MoTa =>
            "Thang chạy tới tận tầng đầu/cuối của chiều hiện tại rồi mới đảo chiều, " +
            "dừng ở các tầng có yêu cầu cùng chiều trên đường đi.";

        public override int? ChonTangDich(ThangMay e)
        {
            var dsDiemDung = e.DiemDungHieuLuc.ToList();
            if (dsDiemDung.Count == 0) return null;

            int hienTai = e.TangHienTai;
            bool oDauCuoi = hienTai == 0 || hienTai == e.TangCaoNhat;

            // Có yêu cầu phục vụ được ngay tại tầng hiện tại
            if (dsDiemDung.Any(s => s.Tang == hienTai && (PhuHopChieu(s, e.HuongDi) || oDauCuoi)))
                return hienTai;

            switch (e.HuongDi)
            {
                case HuongDi.Len:
                    return hienTai < e.TangCaoNhat ? e.TangCaoNhat : 0;   // chạy tới đỉnh, tới đỉnh rồi thì quay xuống
                case HuongDi.Xuong:
                    return hienTai > 0 ? 0 : e.TangCaoNhat;            // chạy tới đáy, tới đáy rồi thì quay lên
                default:
                    // Đang rảnh: chọn hướng có yêu cầu gần nhất
                    var ganNhat = dsDiemDung.OrderBy(s => Math.Abs(s.Tang - hienTai)).First();
                    if (ganNhat.Tang == hienTai) return hienTai;
                    return ganNhat.Tang > hienTai ? e.TangCaoNhat : 0;
            }
        }

        public override bool CoDungTai(ThangMay e, int tang)
        {
            var yeuCauTaiDay = YeuCauTai(e, tang);
            if (yeuCauTaiDay.Count == 0) return false;
            if (yeuCauTaiDay.Any(s => PhuHopChieu(s, e.HuongDi))) return true;
            // Ở tầng đầu/cuối thì thang sẽ đảo chiều nên phục vụ mọi yêu cầu
            return tang == 0 || tang == e.TangCaoNhat;
        }
    }
}
