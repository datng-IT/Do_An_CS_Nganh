using MoPhongThangMay.MoHinh;

namespace MoPhongThangMay.LapLich
{
    /// <summary>
    /// Giao diện thuật toán điều khiển một thang (Strategy pattern).
    /// Mỗi thuật toán (FCFS, SCAN, LOOK) cài đặt giao diện này,
    /// nhờ đó có thể đổi thuật toán lúc chạy mà không sửa lớp ThangMay (tính đa hình).
    /// </summary>
    public interface IThuatToanDieuKhien
    {
        string Ten { get; }
        string MoTa { get; }

        /// <summary>Khi thang đang đứng yên: chọn tầng cần đi tới tiếp theo (null nếu không có việc).</summary>
        int? ChonTangDich(ThangMay thangMay);

        /// <summary>Khi thang đang chạy và vừa tới một tầng: có dừng lại ở tầng này không?</summary>
        bool CoDungTai(ThangMay thangMay, int tang);
    }

    /// <summary>Lớp cơ sở trừu tượng chứa các hàm dùng chung cho các thuật toán.</summary>
    public abstract class ThuatToanCoSo : IThuatToanDieuKhien
    {
        public abstract string Ten { get; }
        public abstract string MoTa { get; }

        public abstract int? ChonTangDich(ThangMay thangMay);
        public abstract bool CoDungTai(ThangMay thangMay, int tang);

        /// <summary>Các yêu cầu đang có tại một tầng.</summary>
        protected static List<YeuCau> YeuCauTai(ThangMay e, int tang)
        {
            return e.DiemDungHieuLuc.Where(s => s.Tang == tang).ToList();
        }

        /// <summary>
        /// Yêu cầu có phục vụ được khi thang đang đi theo chiều <paramref name="huong"/> không:
        /// yêu cầu trong cabin luôn phục vụ được, lời gọi ngoài tầng phải cùng chiều.
        /// </summary>
        protected static bool PhuHopChieu(YeuCau r, HuongDi huong)
        {
            return r.Loai == LoaiYeuCau.TrongCabin || huong == HuongDi.KhongCo || r.HuongGoiTang == huong;
        }

        public override string ToString() => Ten;
    }
}
