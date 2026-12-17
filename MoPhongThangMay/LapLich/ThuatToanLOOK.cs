using MoPhongThangMay.MoHinh;

namespace MoPhongThangMay.LapLich
{
    /// <summary>
    /// LOOK: giống SCAN nhưng thang đảo chiều ngay khi phía trước không còn yêu cầu,
    /// không chạy thừa tới tầng đầu/cuối. Đây là cách thang máy thực tế hoạt động
    /// (còn gọi là điều khiển tập hợp - collective control).
    /// </summary>
    public class ThuatToanLOOK : ThuatToanCoSo
    {
        public override string Ten => "LOOK";

        public override string MoTa =>
            "Giống SCAN nhưng đảo chiều ngay khi phía trước hết yêu cầu. " +
            "Ít quãng đường thừa, thời gian chờ thấp – gần với thang máy thực tế nhất.";

        public override int? ChonTangDich(ThangMay e)
        {
            var dsDiemDung = e.DiemDungHieuLuc.ToList();
            if (dsDiemDung.Count == 0) return null;

            int hienTai = e.TangHienTai;
            bool conPhiaTruoc = e.CoDiemDungPhiaTruoc(e.HuongDi, hienTai);

            // 1. Yêu cầu tại tầng hiện tại: phục vụ nếu cùng chiều, hoặc phía trước đã hết việc (đảo chiều)
            if (dsDiemDung.Any(s => s.Tang == hienTai && (PhuHopChieu(s, e.HuongDi) || !conPhiaTruoc)))
                return hienTai;

            // 2. Tiếp tục theo chiều hiện tại nếu phía trước còn yêu cầu
            if (e.HuongDi == HuongDi.Len && conPhiaTruoc)
                return dsDiemDung.Where(s => s.Tang > hienTai).Min(s => s.Tang);
            if (e.HuongDi == HuongDi.Xuong && conPhiaTruoc)
                return dsDiemDung.Where(s => s.Tang < hienTai).Max(s => s.Tang);

            // 3. Hết yêu cầu phía trước (hoặc đang rảnh): đi tới yêu cầu gần nhất
            return dsDiemDung.OrderBy(s => Math.Abs(s.Tang - hienTai)).ThenBy(s => s.SoThuTu).First().Tang;
        }

        public override bool CoDungTai(ThangMay e, int tang)
        {
            var yeuCauTaiDay = YeuCauTai(e, tang);
            if (yeuCauTaiDay.Count == 0) return false;
            if (yeuCauTaiDay.Any(s => PhuHopChieu(s, e.HuongDi))) return true;
            // Lời gọi ngược chiều: chỉ dừng nếu đây là điểm xa nhất (thang sẽ đảo chiều tại đây)
            return !e.CoDiemDungPhiaTruoc(e.HuongDi, tang);
        }
    }
}
