using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using InternalRequest_Management.Data;
using InternalRequest_Management.Models;

namespace InternalRequest_Management.Services
{
    public class PhamVi
    {
        public bool TatCa { get; set; }
        public List<int> PhongBanIds { get; set; } = new List<int>();
        public string Nhan { get; set; } = "";
    }

    public static class PhamViExt
    {
        // Chỉ giữ các đề nghị do người thuộc phạm vi tạo
        public static IQueryable<HoSoDeNghi> TrongPhamVi(this IQueryable<HoSoDeNghi> q, PhamVi pv)
        {
            if (pv.TatCa) return q;
            var ids = pv.PhongBanIds;
            return q.Where(h => h.NguoiDeNghi!.MaPhongBan != null && ids.Contains(h.NguoiDeNghi.MaPhongBan.Value));
        }
    }

    public class PhamViService
    {
        private readonly ApplicationDbContext _db;

        public PhamViService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<PhamVi> LayAsync(ClaimsPrincipal user)
        {
            if (user.IsInRole(TenVaiTro.QuanTriVien))
                return new PhamVi { TatCa = true, Nhan = "Toàn công ty" };

            int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var me);
            var pbCuaToi = await _db.NguoiDungs.Where(u => u.MaNguoiDung == me)
                .Select(u => u.MaPhongBan).FirstOrDefaultAsync();
            if (pbCuaToi == null)
                return new PhamVi { Nhan = "Bạn chưa thuộc phòng ban nào (hãy nhờ quản trị viên gán phòng ban)" };

            var cap = await _db.PhongBans
                .Select(p => new { p.MaPhongBan, p.MaPhongBanCha, p.TenPhongBan }).ToListAsync();

            // Phòng ban của tôi và mọi phòng ban con cháu
            var ids = new HashSet<int> { pbCuaToi.Value };
            var hangDoi = new Queue<int>();
            hangDoi.Enqueue(pbCuaToi.Value);
            while (hangDoi.Count > 0)
            {
                var cur = hangDoi.Dequeue();
                foreach (var c in cap.Where(x => x.MaPhongBanCha == cur))
                    if (ids.Add(c.MaPhongBan)) hangDoi.Enqueue(c.MaPhongBan);
            }

            // Đứng đầu cả cây phòng ban thì thấy toàn công ty
            if (cap.Count > 0 && ids.Count == cap.Count)
                return new PhamVi { TatCa = true, Nhan = "Toàn công ty" };

            var ten = cap.FirstOrDefault(p => p.MaPhongBan == pbCuaToi.Value)?.TenPhongBan ?? "phòng ban của bạn";
            return new PhamVi
            {
                PhongBanIds = ids.ToList(),
                Nhan = ids.Count > 1 ? $"{ten} và các phòng ban trực thuộc" : ten
            };
        }
    }
}