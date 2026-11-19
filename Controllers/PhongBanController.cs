using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InternalRequest_Management.Data;
using InternalRequest_Management.Models;

namespace InternalRequest_Management.Controllers
{
    [Authorize(Roles = TenVaiTro.QuanTriVien)]
    public class PhongBanController : Controller
    {
        private readonly ApplicationDbContext _db;

        public PhongBanController(ApplicationDbContext db)
        {
            _db = db;
        }

        // ===================== DANH SÁCH DẠNG CÂY =====================
        public async Task<IActionResult> Index(string? tuKhoa)
        {
            var all = await _db.PhongBans.AsNoTracking().ToListAsync();

            var nguoi = await _db.NguoiDungs.Where(u => u.MaPhongBan != null)
                .GroupBy(u => u.MaPhongBan!.Value)
                .Select(g => new { g.Key, Tong = g.Count(), HoatDong = g.Count(u => u.TrangThai) })
                .ToDictionaryAsync(x => x.Key, x => (x.Tong, x.HoatDong));

            var ten = all.ToDictionary(p => p.MaPhongBan, p => p.TenPhongBan);

            int TongCay(int id, int sau)
            {
                nguoi.TryGetValue(id, out var n);
                int t = n.Tong;
                if (sau > 20) return t;
                foreach (var c in all.Where(x => x.MaPhongBanCha == id)) t += TongCay(c.MaPhongBan, sau + 1);
                return t;
            }

            var rows = new List<PhongBanRow>();
            var daDuyet = new HashSet<int>();

            void Duyet(int? cha, int cap)
            {
                foreach (var p in all.Where(x => x.MaPhongBanCha == cha).OrderBy(x => x.TenPhongBan))
                {
                    if (!daDuyet.Add(p.MaPhongBan)) continue;
                    nguoi.TryGetValue(p.MaPhongBan, out var n);
                    var con = all.Where(x => x.MaPhongBanCha == p.MaPhongBan).ToList();
                    rows.Add(new PhongBanRow
                    {
                        PhongBan = p,
                        Cap = cap,
                        TenCha = p.MaPhongBanCha.HasValue && ten.ContainsKey(p.MaPhongBanCha.Value) ? ten[p.MaPhongBanCha.Value] : null,
                        SoNguoi = n.Tong,
                        SoNguoiHoatDong = n.HoatDong,
                        SoNguoiCaCay = p.MaPhongBanCha == null ? n.Tong : TongCay(p.MaPhongBan, 0),
                        SoCon = con.Count,
                        SoConHoatDong = con.Count(c => c.TrangThai)
                    });
                    Duyet(p.MaPhongBan, cap + 1);
                }
            }
            Duyet(null, 0);

            bool dangTim = !string.IsNullOrWhiteSpace(tuKhoa);
            if (dangTim)
            {
                var k = tuKhoa!.Trim();
                rows = rows.Where(r => r.PhongBan.TenPhongBan.Contains(k, StringComparison.OrdinalIgnoreCase)
                                    || (r.TenCha != null && r.TenCha.Contains(k, StringComparison.OrdinalIgnoreCase))).ToList();
                foreach (var r in rows) r.Cap = 0; // đang tìm thì hiển thị phẳng
            }

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.DangTim = dangTim;
            return View(rows);
        }

        // ===================== CHI TIẾT: thành viên chia theo phòng/tổ =====================
        private static bool CoTuKhoaTruong(string? chucDanh) =>
            !string.IsNullOrEmpty(chucDanh)
            && (chucDanh.Contains("trưởng", StringComparison.OrdinalIgnoreCase)
                || chucDanh.Contains("phó", StringComparison.OrdinalIgnoreCase)
                || chucDanh.Contains("giám đốc", StringComparison.OrdinalIgnoreCase));

        // Thứ tự lãnh đạo khi xem Ban Giám đốc: Chủ tịch, Tổng giám đốc/CEO, các giám đốc, phó, còn lại
        private static int HangLanhDao(string? chucDanh)
        {
            var c = (chucDanh ?? "").ToLowerInvariant();
            if (c.Contains("chủ tịch")) return 0;
            if (c.Contains("tổng giám đốc") || c.Contains("ceo")) return 1;
            if (c.Contains("phó")) return 3;
            if (c.Contains("giám đốc")) return 2;
            return 4;
        }

        public async Task<IActionResult> ChiTiet(int id)
        {
            var all = await _db.PhongBans.AsNoTracking().ToListAsync();
            var goc = all.FirstOrDefault(p => p.MaPhongBan == id);
            if (goc == null) return NotFound();

            // Phòng ban cấp cao nhất (Ban Giám đốc) chỉ gồm thành viên của chính nó
            bool laGoc = goc.MaPhongBanCha == null;

            var thuTu = new List<(PhongBan Pb, int Cap)>();
            var da = new HashSet<int>();
            void Duyet(PhongBan p, int cap)
            {
                if (!da.Add(p.MaPhongBan)) return;
                thuTu.Add((p, cap));
                if (laGoc) return;
                foreach (var c in all.Where(x => x.MaPhongBanCha == p.MaPhongBan).OrderBy(x => x.TenPhongBan))
                    Duyet(c, cap + 1);
            }
            Duyet(goc, 0);

            var ids = thuTu.Select(t => t.Pb.MaPhongBan).ToList();
            var users = await _db.NguoiDungs
                .Include(u => u.ChucDanh)
                .Include(u => u.NguoiDungVaiTros).ThenInclude(x => x.VaiTro)
                .Where(u => u.MaPhongBan != null && ids.Contains(u.MaPhongBan.Value))
                .ToListAsync();

            // Người đang là quản lý trực tiếp của ai đó trong phòng
            var laQuanLy = users.Where(u => u.MaNguoiQuanLy != null).Select(u => u.MaNguoiQuanLy!.Value).ToHashSet();
            bool LaTruong(NguoiDung u) => CoTuKhoaTruong(u.ChucDanh?.TenChucDanh) || laQuanLy.Contains(u.MaNguoiDung);

            var nhom = thuTu.Select(t =>
            {
                var ds = users.Where(u => u.MaPhongBan == t.Pb.MaPhongBan).ToList();
                return new PhongBanNhom
                {
                    PhongBan = t.Pb,
                    Cap = t.Cap,
                    Truong = ds.Where(LaTruong)
                        .OrderBy(u => laGoc ? HangLanhDao(u.ChucDanh?.TenChucDanh) : 0)
                        .ThenBy(u => u.HoTen).ToList(),
                    ThanhVien = ds.Where(u => !LaTruong(u)).OrderBy(u => u.HoTen).ToList()
                };
            }).ToList();

            // Phòng cấp cao nhất: liệt kê các phòng ban trực thuộc kèm số người
            var conTrucThuoc = new List<PbCon>();
            if (laGoc)
            {
                var dem = await _db.NguoiDungs.Where(u => u.MaPhongBan != null)
                    .GroupBy(u => u.MaPhongBan!.Value)
                    .Select(g => new { g.Key, Dem = g.Count() })
                    .ToDictionaryAsync(x => x.Key, x => x.Dem);
                conTrucThuoc = all.Where(p => p.MaPhongBanCha == goc.MaPhongBan)
                    .OrderBy(p => p.TenPhongBan)
                    .Select(p => new PbCon
                    {
                        Ma = p.MaPhongBan,
                        Ten = p.TenPhongBan,
                        SoNguoi = dem.TryGetValue(p.MaPhongBan, out var so) ? so : 0,
                        TrangThai = p.TrangThai
                    }).ToList();
            }

            return View(new PhongBanChiTietVm
            {
                PhongBan = goc,
                TenCha = all.FirstOrDefault(p => p.MaPhongBan == goc.MaPhongBanCha)?.TenPhongBan,
                LaGoc = laGoc,
                TongNguoi = users.Count,
                Nhom = nhom,
                ConTrucThuoc = conTrucThuoc
            });
        }
        // ===================== THÊM =====================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await NapDanhSach(0);
            return View("Form", new PhongBanVm());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PhongBanVm vm)
        {
            await KiemTra(vm);
            if (!ModelState.IsValid)
            {
                await NapDanhSach(0);
                return View("Form", vm);
            }

            _db.PhongBans.Add(new PhongBan
            {
                TenPhongBan = vm.TenPhongBan.Trim(),
                MaPhongBanCha = vm.MaPhongBanCha,
                TrangThai = true
            });
            await _db.SaveChangesAsync();

            TempData["ThongBao"] = "Đã thêm phòng ban.";
            return RedirectToAction(nameof(Index));
        }

        // ===================== SỬA =====================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var p = await _db.PhongBans.FindAsync(id);
            if (p == null) return NotFound();

            await NapDanhSach(id);
            return View("Form", new PhongBanVm
            {
                MaPhongBan = p.MaPhongBan,
                TenPhongBan = p.TenPhongBan,
                MaPhongBanCha = p.MaPhongBanCha
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PhongBanVm vm)
        {
            var p = await _db.PhongBans.FindAsync(vm.MaPhongBan);
            if (p == null) return NotFound();

            await KiemTra(vm);
            if (!ModelState.IsValid)
            {
                await NapDanhSach(vm.MaPhongBan);
                return View("Form", vm);
            }

            p.TenPhongBan = vm.TenPhongBan.Trim();
            p.MaPhongBanCha = vm.MaPhongBanCha;
            await _db.SaveChangesAsync();

            TempData["ThongBao"] = "Đã cập nhật phòng ban.";
            return RedirectToAction(nameof(Index));
        }

        // ===================== NGỪNG HOẠT ĐỘNG / BẬT LẠI =====================
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DoiTrangThai(int id)
        {
            var p = await _db.PhongBans.FindAsync(id);
            if (p == null) return NotFound();

            p.TrangThai = !p.TrangThai;
            await _db.SaveChangesAsync();

            TempData["ThongBao"] = p.TrangThai ? "Đã bật lại phòng ban." : "Đã ngừng hoạt động phòng ban.";
            return RedirectToAction(nameof(Index));
        }

        // ===================== XÓA (chỉ khi trống) =====================
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Xoa(int id)
        {
            var p = await _db.PhongBans.FindAsync(id);
            if (p == null) return NotFound();

            bool coNguoi = await _db.NguoiDungs.AnyAsync(u => u.MaPhongBan == id);
            bool coCon = await _db.PhongBans.AnyAsync(x => x.MaPhongBanCha == id);
            if (coNguoi || coCon)
            {
                TempData["Loi"] = "Không thể xóa phòng ban còn người dùng hoặc còn phòng ban con. Bạn có thể ngừng hoạt động thay vì xóa.";
                return RedirectToAction(nameof(Index));
            }

            _db.PhongBans.Remove(p);
            await _db.SaveChangesAsync();
            TempData["ThongBao"] = "Đã xóa phòng ban.";
            return RedirectToAction(nameof(Index));
        }

        // ===================== HÀM DÙNG CHUNG =====================
        private async Task<HashSet<int>> LayConChau(int maGoc)
        {
            var cap = await _db.PhongBans.Select(p => new { p.MaPhongBan, p.MaPhongBanCha }).ToListAsync();
            var kq = new HashSet<int>();
            var hangDoi = new Queue<int>();
            hangDoi.Enqueue(maGoc);
            while (hangDoi.Count > 0)
            {
                var cur = hangDoi.Dequeue();
                foreach (var c in cap.Where(x => x.MaPhongBanCha == cur))
                    if (kq.Add(c.MaPhongBan)) hangDoi.Enqueue(c.MaPhongBan);
            }
            return kq;
        }

        private async Task NapDanhSach(int maHienTai)
        {
            var ds = await _db.PhongBans.OrderBy(p => p.TenPhongBan).ToListAsync();
            if (maHienTai > 0)
            {
                var loai = await LayConChau(maHienTai);
                loai.Add(maHienTai);
                ds = ds.Where(p => !loai.Contains(p.MaPhongBan)).ToList();
            }
            ViewBag.ChaList = ds;
        }

        private async Task KiemTra(PhongBanVm vm)
        {
            var ten = vm.TenPhongBan?.Trim() ?? "";
            if (ten != "" && await _db.PhongBans.AnyAsync(x => x.TenPhongBan == ten && x.MaPhongBan != vm.MaPhongBan))
                ModelState.AddModelError(nameof(vm.TenPhongBan), "Tên phòng ban đã tồn tại.");

            if (vm.MaPhongBanCha.HasValue)
            {
                if (!await _db.PhongBans.AnyAsync(x => x.MaPhongBan == vm.MaPhongBanCha))
                    ModelState.AddModelError(nameof(vm.MaPhongBanCha), "Phòng ban cấp trên không tồn tại.");
                else if (vm.MaPhongBan != 0)
                {
                    if (vm.MaPhongBanCha == vm.MaPhongBan)
                        ModelState.AddModelError(nameof(vm.MaPhongBanCha), "Không thể chọn chính nó làm cấp trên.");
                    else if ((await LayConChau(vm.MaPhongBan)).Contains(vm.MaPhongBanCha.Value))
                        ModelState.AddModelError(nameof(vm.MaPhongBanCha), "Lựa chọn này tạo vòng (đó là phòng ban trực thuộc của chính phòng ban này).");
                }
            }
        }
    }
}