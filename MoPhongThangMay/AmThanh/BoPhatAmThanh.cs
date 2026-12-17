using System.Media;
using System.Text;

namespace MoPhongThangMay.AmThanh
{
    /// <summary>
    /// Phát âm thanh cửa thang mô phỏng theo thang máy thật. Âm thanh được tổng hợp ngay trong code
    /// (không cần file .wav đi kèm). Đặt Bat = false để tắt tiếng.
    ///  - Mở cửa : chuông "ting-tong" báo thang tới + tiếng động cơ cửa trượt (rì rì tăng dần).
    ///  - Đóng cửa: tiếng động cơ cửa trượt (giảm dần) + tiếng "cạch" khi hai cánh cửa khép lại.
    /// </summary>
    public class BoPhatAmThanh : IDisposable
    {
        private const int TanSoLayMau = 44100;   // mẫu / giây
        private const double HeSoAmLuong = 0.85; // âm lượng chung (giữ < 1 để không bị vỡ tiếng)

        private readonly SoundPlayer _moCua;
        private readonly SoundPlayer _dongCua;
        private bool _bat = true;

        public BoPhatAmThanh()
        {
            _moCua = TaoNguoiPhat(TaoTiengMoCua());
            _dongCua = TaoNguoiPhat(TaoTiengDongCua());
        }

        /// <summary>true: có tiếng; false: tắt tiếng (đang phát dở thì dừng ngay).</summary>
        public bool Bat
        {
            get => _bat;
            set
            {
                _bat = value;
                if (!value) Dung();
            }
        }

        public void PhatMoCua() => Phat(_moCua);
        public void PhatDongCua() => Phat(_dongCua);

        private void Phat(SoundPlayer nguoiPhat)
        {
            if (!_bat) return;
            try { nguoiPhat.Play(); }   // Play() chạy nền, không làm đứng giao diện
            catch (Exception) { /* máy không có loa / thiết bị âm thanh: bỏ qua */ }
        }

        private void Dung()
        {
            try { _moCua.Stop(); _dongCua.Stop(); }
            catch (Exception) { }
        }

        // ===================== Tạo âm thanh =====================

        /// <summary>Chuông "ting-tong" (Mi → Đô) cùng tiếng động cơ cửa mở.</summary>
        private static double[] TaoTiengMoCua()
        {
            var mau = new double[(int)(TanSoLayMau * 1.6)];
            ThemChuong(mau, 0.00, 1319, 0.9, 0.55);   // "ting"  – Mi6
            ThemChuong(mau, 0.38, 1047, 1.2, 0.55);   // "tong"  – Đô6
            ThemDongCoCua(mau, 0.10, 1.0, true, 0.30);
            return mau;
        }

        /// <summary>Động cơ cửa đóng rồi "cạch" khi cửa khép hẳn.</summary>
        private static double[] TaoTiengDongCua()
        {
            var mau = new double[(int)(TanSoLayMau * 1.3)];
            ThemDongCoCua(mau, 0.00, 1.0, false, 0.30);
            ThemTiengCachCua(mau, 0.93, 0.50);
            return mau;
        }

        /// <summary>
        /// Một tiếng chuông: tổng của vài họa âm, mỗi họa âm tắt dần với tốc độ riêng
        /// (họa âm cao tắt nhanh hơn) nên nghe giống chuông kim loại hơn là sóng sin thuần.
        /// </summary>
        private static void ThemChuong(double[] mau, double batDauGiay, double tanSo, double doDaiGiay, double bienDo)
        {
            // { tỉ lệ tần số, biên độ, tốc độ tắt dần }
            double[,] hoaAm =
            {
                { 1.0, 1.00, 3.5 },
                { 2.0, 0.30, 6.0 },
                { 3.0, 0.10, 9.0 },
                { 4.2, 0.06, 14.0 }
            };

            int batDau = (int)(batDauGiay * TanSoLayMau);
            int soMau = (int)(doDaiGiay * TanSoLayMau);
            for (int k = 0; k < soMau && batDau + k < mau.Length; k++)
            {
                double t = k / (double)TanSoLayMau;
                double tong = 0;
                for (int j = 0; j < hoaAm.GetLength(0); j++)
                    tong += hoaAm[j, 1] * Math.Exp(-hoaAm[j, 2] * t) * Math.Sin(2 * Math.PI * tanSo * hoaAm[j, 0] * t);

                double vao = Math.Min(1.0, t / 0.002);   // vào nhẹ 2 ms để không bị "tách"
                mau[batDau + k] += tong * vao * bienDo;
            }
        }

        /// <summary>
        /// Tiếng động cơ cửa trượt: tiếng ù trầm có cao độ trượt (lên khi mở, xuống khi đóng)
        /// cộng tiếng ma sát (nhiễu đã lọc), to dần rồi nhỏ dần trong suốt thời gian cửa chạy.
        /// </summary>
        private static void ThemDongCoCua(double[] mau, double batDauGiay, double doDaiGiay, bool tangDan, double bienDo)
        {
            var ngauNhien = new Random(7);   // hạt giống cố định → âm thanh luôn giống nhau
            int batDau = (int)(batDauGiay * TanSoLayMau);
            int soMau = (int)(doDaiGiay * TanSoLayMau);
            double nhieuLoc = 0, pha = 0;

            for (int k = 0; k < soMau && batDau + k < mau.Length; k++)
            {
                double x = k / (double)soMau;                     // 0 → 1
                double bao = Math.Sin(Math.PI * x);               // to dần rồi nhỏ dần
                bao *= bao;

                nhieuLoc += 0.08 * ((ngauNhien.NextDouble() * 2 - 1) - nhieuLoc);   // lọc thông thấp
                double tanSoU = tangDan ? 110 + 50 * x : 160 - 50 * x;
                pha += 2 * Math.PI * tanSoU / TanSoLayMau;
                double u = 0.5 * Math.Sin(pha) + 0.2 * Math.Sin(2 * pha);

                mau[batDau + k] += (nhieuLoc * 3.0 + u * 0.6) * bao * bienDo;
            }
        }

        /// <summary>Tiếng "cạch" trầm ngắn khi hai cánh cửa khép lại.</summary>
        private static void ThemTiengCachCua(double[] mau, double batDauGiay, double bienDo)
        {
            var ngauNhien = new Random(3);
            int batDau = (int)(batDauGiay * TanSoLayMau);
            int soMau = (int)(0.15 * TanSoLayMau);

            for (int k = 0; k < soMau && batDau + k < mau.Length; k++)
            {
                double t = k / (double)TanSoLayMau;
                double thump = Math.Sin(2 * Math.PI * 85 * t) * Math.Exp(-t * 35);              // tiếng "thịch" trầm
                double click = (ngauNhien.NextDouble() * 2 - 1) * Math.Exp(-t * 120) * 0.6;     // tiếng "tách" ngắn
                mau[batDau + k] += (thump + click) * bienDo;
            }
        }

        // ===================== Đóng gói thành file WAV =====================

        private static SoundPlayer TaoNguoiPhat(double[] mau)
        {
            var nguoiPhat = new SoundPlayer(new MemoryStream(TaoWav(mau)));
            nguoiPhat.Load();
            return nguoiPhat;
        }

        /// <summary>Đổi mảng mẫu (−1..1) thành file WAV PCM 16-bit mono trong bộ nhớ.</summary>
        private static byte[] TaoWav(double[] mau)
        {
            int soByteDuLieu = mau.Length * 2;

            var bo = new MemoryStream();
            using (var viet = new BinaryWriter(bo, Encoding.ASCII, true))
            {
                viet.Write(Encoding.ASCII.GetBytes("RIFF"));
                viet.Write(36 + soByteDuLieu);
                viet.Write(Encoding.ASCII.GetBytes("WAVE"));
                viet.Write(Encoding.ASCII.GetBytes("fmt "));
                viet.Write(16);                    // kích thước khối fmt
                viet.Write((short)1);              // PCM
                viet.Write((short)1);              // mono
                viet.Write(TanSoLayMau);
                viet.Write(TanSoLayMau * 2);       // byte / giây
                viet.Write((short)2);              // block align
                viet.Write((short)16);             // bit / mẫu
                viet.Write(Encoding.ASCII.GetBytes("data"));
                viet.Write(soByteDuLieu);

                int soMauMo = (int)(0.03 * TanSoLayMau);   // tắt dần 30 ms cuối để không bị "tách"
                for (int i = 0; i < mau.Length; i++)
                {
                    double v = mau[i] * HeSoAmLuong;
                    int conLai = mau.Length - i;
                    if (conLai < soMauMo) v *= conLai / (double)soMauMo;
                    v = Math.Max(-1.0, Math.Min(1.0, v));
                    viet.Write((short)(v * short.MaxValue));
                }
            }
            return bo.ToArray();
        }

        public void Dispose()
        {
            _moCua.Dispose();
            _dongCua.Dispose();
        }
    }
}