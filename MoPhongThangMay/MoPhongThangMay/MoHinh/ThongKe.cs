namespace MoPhongThangMay.MoHinh
{
    /// <summary>Thống kê hiệu năng để so sánh các thuật toán.</summary>
    public class ThongKe
    {
        private double _tongThoiGianCho;
        private double _tongThoiGianDi;

        public int SoKhachDaDon { get; private set; }
        public int SoKhachDaDen { get; private set; }
        public double ThoiGianChoLonNhat { get; private set; }

        public double ThoiGianChoTB => SoKhachDaDon == 0 ? 0 : _tongThoiGianCho / SoKhachDaDon;
        public double ThoiGianDiTB => SoKhachDaDen == 0 ? 0 : _tongThoiGianDi / SoKhachDaDen;

        public void GhiNhanVaoThang(HanhKhach p)
        {
            SoKhachDaDon++;
            _tongThoiGianCho += p.ThoiGianCho;
            ThoiGianChoLonNhat = Math.Max(ThoiGianChoLonNhat, p.ThoiGianCho);
        }

        public void GhiNhanDenNoi(HanhKhach p)
        {
            SoKhachDaDen++;
            _tongThoiGianDi += p.ThoiGianDi;
        }
    }
}
