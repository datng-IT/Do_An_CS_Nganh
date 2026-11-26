using MoPhongThangMay.MoHinh;

namespace MoPhongThangMay.LapLich
{
    /// <summary>
    /// FCFS (First Come First Served): phục vụ lần lượt từng yêu cầu theo thứ tự xuất hiện,
    /// không dừng ở các tầng đi ngang qua. Dùng làm phương án đối chứng.
    /// </summary>
    public class ThuatToanFCFS : ThuatToanCoSo
    {
        public override string Ten => "FCFS";

        public override string MoTa =>
            "Đến trước phục vụ trước: thang đi thẳng tới yêu cầu cũ nhất, không dừng giữa đường. " +
            "Đơn giản nhưng thang chạy lên xuống nhiều, thời gian chờ lớn.";

        public override int? ChonTangDich(ThangMay thangMay)
        {
            return YeuCauCuNhat(thangMay)?.Tang;
        }

        public override bool CoDungTai(ThangMay thangMay, int tang)
        {
            return YeuCauCuNhat(thangMay)?.Tang == tang;
        }

        private static YeuCau YeuCauCuNhat(ThangMay e)
        {
            return e.DiemDungHieuLuc.OrderBy(s => s.SoThuTu).FirstOrDefault();
        }
    }
}
