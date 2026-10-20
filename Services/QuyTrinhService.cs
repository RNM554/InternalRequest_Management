using Microsoft.EntityFrameworkCore;
using InternalRequest_Management.Data;
using InternalRequest_Management.Models;

namespace InternalRequest_Management.Services
{
    // Xử lý luồng chuyển bước. Hàm này chỉ thêm dữ liệu vào context,
    // việc SaveChanges do controller gọi để mọi thay đổi nằm trong một lần lưu.
    public class QuyTrinhService
    {
        private readonly ApplicationDbContext _db;

        public QuyTrinhService(ApplicationDbContext db)
        {
            _db = db;
        }

        public void GhiLichSu(HoSoDeNghi h, int maNguoi, string noiDung)
        {
            h.LichSuXuLys.Add(new LichSuXuLy
            {
                MaNguoiDung = maNguoi,
                NoiDung = noiDung,
                ThoiDiem = DateTime.Now
            });
        }

        // Mở một dòng xử lý mới cho bước, hạn = giờ nhận + số giờ quy định
        public void MoBuoc(HoSoDeNghi h, BuocQuyTrinh buoc, int maNguoiXuLy)
        {
            var now = DateTime.Now;
            h.MaBuoc = buoc.MaBuoc;
            h.BuocXuLyHoSos.Add(new BuocXuLyHoSo
            {
                MaBuoc = buoc.MaBuoc,
                MaNguoiDung = maNguoiXuLy,
                ThoiDiemNhan = now,
                HanXuLy = now.AddHours(buoc.ThoiHanXuLyGio)
            });
        }

        // Gửi đề nghị lần đầu (từ Nháp). Trả về null nếu thành công, ngược lại trả về thông báo lỗi.
        public async Task<string?> GuiAsync(HoSoDeNghi h, int maNguoiThaoTac)
        {
            var loai = await _db.LoaiDeNghis.FindAsync(h.MaLoai);
            if (loai == null || !loai.TrangThaiSuDung)
                return "Loại đề nghị này đã ngừng sử dụng, không thể gửi.";

            var qt = await _db.QuyTrinhPheDuyets
                .Include(q => q.BuocQuyTrinhs).ThenInclude(b => b.NguoiXuLy)
                .Where(q => q.MaLoai == h.MaLoai && q.TrangThaiApDung)
                .OrderByDescending(q => q.PhienBan)
                .FirstOrDefaultAsync();

            if (qt == null)
                return "Loại đề nghị này chưa có quy trình phê duyệt đang áp dụng. Vui lòng liên hệ quản trị viên.";

            // Tìm bước đầu tiên có người xử lý khác người đề nghị
            BuocQuyTrinh? dau = null;
            foreach (var b in qt.BuocQuyTrinhs.OrderBy(b => b.ThuTuBuoc))
            {
                if (b.MaNguoiDung == h.MaNguoiDung)
                {
                    GhiLichSu(h, maNguoiThaoTac, $"Bỏ qua bước \"{b.TenBuoc}\" vì người xử lý trùng người đề nghị");
                    continue;
                }
                dau = b;
                break;
            }

            if (dau == null)
                return "Không có người phê duyệt phù hợp trong quy trình (các bước đều do chính bạn xử lý). Vui lòng liên hệ quản trị viên.";

            h.MaQuyTrinh = qt.MaQuyTrinh;
            h.TrangThai = TrangThaiHoSo.ChoDuyet;
            MoBuoc(h, dau, dau.MaNguoiDung);
            GhiLichSu(h, maNguoiThaoTac, $"Gửi đề nghị, chuyển đến bước \"{dau.TenBuoc}\" ({dau.NguoiXuLy?.HoTen})");
            return null;
        }

        // Gửi lại sau khi chỉnh sửa: quay về đúng bước và đúng người đã yêu cầu chỉnh sửa
        public async Task<string?> GuiLaiAsync(HoSoDeNghi h, int maNguoiThaoTac)
        {
            var cu = await _db.BuocXuLyHoSos
                .Where(x => x.MaHoSo == h.MaHoSo && x.KetQua == KetQuaXuLy.YeuCauChinhSua)
                .OrderByDescending(x => x.ThoiDiemHoanTat)
                .FirstOrDefaultAsync();
            if (cu == null)
                return "Không xác định được bước cần quay lại.";

            var buoc = await _db.BuocQuyTrinhs.FindAsync(cu.MaBuoc);
            if (buoc == null)
                return "Bước xử lý không còn tồn tại.";

            h.TrangThai = TrangThaiHoSo.ChoDuyet;
            MoBuoc(h, buoc, cu.MaNguoiDung);
            GhiLichSu(h, maNguoiThaoTac, $"Cập nhật và gửi lại, chuyển về bước \"{buoc.TenBuoc}\"");
            return null;
        }
    }
}