using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InternalRequest_Management.Data;
using InternalRequest_Management.Models;

namespace InternalRequest_Management.Controllers
{
    [Authorize(Roles = TenVaiTro.QuanTriVien)]
    public class LoaiDeNghiController : Controller
    {
        private readonly ApplicationDbContext _db;

        public LoaiDeNghiController(ApplicationDbContext db)
        {
            _db = db;
        }

        private static string KhoaNhom(string? ma) => NhomDeNghi.LaNhomChuan(ma) ? ma! : "KHAC";

        public async Task<IActionResult> Index(string? nhom, string? tuKhoa)
        {
            var ds = await _db.LoaiDeNghis.ToListAsync();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                var k = tuKhoa.Trim();
                ds = ds.Where(x => x.TenLoai.Contains(k, StringComparison.OrdinalIgnoreCase)
                                || NhomDeNghi.Ten(x.MaKyThuat).Contains(k, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            ViewBag.Dem = ds.GroupBy(x => KhoaNhom(x.MaKyThuat)).ToDictionary(g => g.Key, g => g.Count());
            ViewBag.Tong = ds.Count;

            if (!string.IsNullOrEmpty(nhom))
                ds = ds.Where(x => KhoaNhom(x.MaKyThuat) == nhom).ToList();

            ds = ds.OrderBy(x => NhomDeNghi.ThuTu(x.MaKyThuat)).ThenBy(x => x.TenLoai).ToList();

            // Số đề nghị chưa xử lý xong theo từng loại (cảnh báo khi ngừng sử dụng)
            ViewBag.ChuaXong = await _db.HoSoDeNghis
                .Where(h => h.TrangThai == TrangThaiHoSo.ChoDuyet || h.TrangThai == TrangThaiHoSo.ChoChinhSua)
                .GroupBy(h => h.MaLoai)
                .Select(g => new { MaLoai = g.Key, Dem = g.Count() })
                .ToDictionaryAsync(x => x.MaLoai, x => x.Dem);

            // Loại đã có hồ sơ thì không xóa được
            ViewBag.CoHoSo = (await _db.HoSoDeNghis.Select(h => h.MaLoai).Distinct().ToListAsync()).ToHashSet();
            ViewBag.SoQuyTrinh = await _db.QuyTrinhPheDuyets
                .GroupBy(q => q.MaLoai)
                .Select(g => new { g.Key, Dem = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Dem);

            ViewBag.Nhom = nhom ?? "";
            ViewBag.TuKhoa = tuKhoa;
            return View(ds);
        }

        [HttpGet]
        public IActionResult Create(string? nhom)
        {
            return View("Form", new LoaiDeNghiVm { MaKyThuat = NhomDeNghi.LaNhomChuan(nhom) ? nhom! : "" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LoaiDeNghiVm vm)
        {
            await KiemTra(vm, kiemNhom: true);
            if (!ModelState.IsValid) return View("Form", vm);

            _db.LoaiDeNghis.Add(new LoaiDeNghi
            {
                TenLoai = vm.TenLoai.Trim(),
                MaKyThuat = vm.MaKyThuat,
                TrangThaiSuDung = vm.TrangThaiSuDung
            });
            await _db.SaveChangesAsync();

            TempData["ThongBao"] = "Đã tạo loại đề nghị mới.";
            return RedirectToAction(nameof(Index), new { nhom = vm.MaKyThuat });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var x = await _db.LoaiDeNghis.FindAsync(id);
            if (x == null) return NotFound();

            ViewBag.KhoaNhom = await _db.HoSoDeNghis.AnyAsync(h => h.MaLoai == id);
            return View("Form", new LoaiDeNghiVm
            {
                MaLoai = x.MaLoai,
                TenLoai = x.TenLoai,
                MaKyThuat = x.MaKyThuat,
                TrangThaiSuDung = x.TrangThaiSuDung
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(LoaiDeNghiVm vm)
        {
            var x = await _db.LoaiDeNghis.FindAsync(vm.MaLoai);
            if (x == null) return NotFound();

            // Loại đã có hồ sơ thì không được đổi nhóm
            bool khoa = await _db.HoSoDeNghis.AnyAsync(h => h.MaLoai == vm.MaLoai);
            if (khoa) vm.MaKyThuat = x.MaKyThuat;

            await KiemTra(vm, kiemNhom: !khoa);
            if (!ModelState.IsValid)
            {
                ViewBag.KhoaNhom = khoa;
                return View("Form", vm);
            }

            x.TenLoai = vm.TenLoai.Trim();
            x.MaKyThuat = vm.MaKyThuat;
            x.TrangThaiSuDung = vm.TrangThaiSuDung;
            await _db.SaveChangesAsync();

            TempData["ThongBao"] = "Đã cập nhật loại đề nghị.";
            return RedirectToAction(nameof(Index), new { nhom = vm.MaKyThuat });
        }

        // Ngừng sử dụng / bật lại
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DoiTrangThai(int id, string? nhom)
        {
            var x = await _db.LoaiDeNghis.FindAsync(id);
            if (x == null) return NotFound();

            x.TrangThaiSuDung = !x.TrangThaiSuDung;
            await _db.SaveChangesAsync();

            TempData["ThongBao"] = x.TrangThaiSuDung ? "Đã bật lại loại đề nghị." : "Đã ngừng sử dụng loại đề nghị.";
            return RedirectToAction(nameof(Index), new { nhom });
        }

        // Xóa loại đề nghị (kèm các quy trình của loại đó). Chỉ xóa được khi chưa có hồ sơ.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Xoa(int id, string? nhom)
        {
            var x = await _db.LoaiDeNghis.FindAsync(id);
            if (x == null) return NotFound();

            if (await _db.HoSoDeNghis.AnyAsync(h => h.MaLoai == id))
            {
                TempData["Loi"] = "Không thể xóa loại đề nghị đã có hồ sơ. Bạn có thể ngừng sử dụng thay vì xóa.";
                return RedirectToAction(nameof(Index), new { nhom });
            }

            var qts = await _db.QuyTrinhPheDuyets.Include(q => q.BuocQuyTrinhs).Where(q => q.MaLoai == id).ToListAsync();
            foreach (var q in qts) _db.BuocQuyTrinhs.RemoveRange(q.BuocQuyTrinhs);
            _db.QuyTrinhPheDuyets.RemoveRange(qts);
            _db.LoaiDeNghis.Remove(x);
            await _db.SaveChangesAsync();

            TempData["ThongBao"] = "Đã xóa loại đề nghị.";
            return RedirectToAction(nameof(Index), new { nhom });
        }

        private async Task KiemTra(LoaiDeNghiVm vm, bool kiemNhom)
        {
            if (kiemNhom && !NhomDeNghi.LaNhomChuan(vm.MaKyThuat))
                ModelState.AddModelError(nameof(vm.MaKyThuat), "Vui lòng chọn một trong ba nhóm: Nghỉ phép, Công tác, Tổ chức hoạt động.");

            var ten = vm.TenLoai?.Trim() ?? "";
            if (ten != "" && await _db.LoaiDeNghis.AnyAsync(x => x.MaKyThuat == vm.MaKyThuat && x.TenLoai == ten && x.MaLoai != vm.MaLoai))
                ModelState.AddModelError(nameof(vm.TenLoai), "Tên loại này đã tồn tại trong cùng nhóm.");
        }
    }
}