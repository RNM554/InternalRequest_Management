using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InternalRequest_Management.Data;
using InternalRequest_Management.Models;

namespace InternalRequest_Management.Controllers
{
    [Authorize(Roles = TenVaiTro.NguoiPheDuyet + "," + TenVaiTro.QuanTriVien)]
    public class ThongKeController : Controller
    {
        private const int MauNhoDuoi = 5;
        private readonly ApplicationDbContext _db;

        public ThongKeController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index(DateTime? tuNgay, DateTime? denNgay, int? maLoai)
        {
            var vm = await Tinh(tuNgay, denNgay, maLoai);
            ViewBag.LoaiList = await _db.LoaiDeNghis.OrderBy(x => x.TenLoai).ToListAsync();
            return View(vm);
        }

        public async Task<IActionResult> XuatExcel(DateTime? tuNgay, DateTime? denNgay, int? maLoai)
        {
            var vm = await Tinh(tuNgay, denNgay, maLoai);

            using var wb = new XLWorkbook();

            var ws1 = wb.Worksheets.Add("Thống kê theo bước");
            string[] h1 = { "Hạng", "Loại đề nghị", "Quy trình", "Phiên bản", "Bước", "Số lượt xử lý",
                            "TB (giờ)", "Lớn nhất (giờ)", "Số lượt quá hạn", "Tỷ lệ quá hạn (%)", "Ghi chú" };
            for (int c = 0; c < h1.Length; c++) ws1.Cell(1, c + 1).Value = h1[c];
            int r = 2;
            foreach (var b in vm.Buocs)
            {
                ws1.Cell(r, 1).Value = b.Hang;
                ws1.Cell(r, 2).Value = b.TenLoai;
                ws1.Cell(r, 3).Value = b.TenQuyTrinh;
                ws1.Cell(r, 4).Value = b.PhienBan;
                ws1.Cell(r, 5).Value = b.TenBuoc;
                ws1.Cell(r, 6).Value = b.SoLuot;
                ws1.Cell(r, 7).Value = Math.Round(b.TbGio, 2);
                ws1.Cell(r, 8).Value = Math.Round(b.MaxGio, 2);
                ws1.Cell(r, 9).Value = b.SoQuaHan;
                ws1.Cell(r, 10).Value = Math.Round(b.TyLeQuaHan, 1);
                ws1.Cell(r, 11).Value = b.MauNho ? "Mẫu nhỏ, chỉ tham khảo" : "";
                r++;
            }
            ws1.Row(1).Style.Font.Bold = true;
            ws1.Columns().AdjustToContents();

            var ws2 = wb.Worksheets.Add("Thống kê theo người xử lý");
            string[] h2 = { "Người xử lý", "Số lượt xử lý", "TB (giờ)", "Số lượt quá hạn" };
            for (int c = 0; c < h2.Length; c++) ws2.Cell(1, c + 1).Value = h2[c];
            r = 2;
            foreach (var n in vm.Nguois)
            {
                ws2.Cell(r, 1).Value = n.HoTen;
                ws2.Cell(r, 2).Value = n.SoLuot;
                ws2.Cell(r, 3).Value = Math.Round(n.TbGio, 2);
                ws2.Cell(r, 4).Value = n.SoQuaHan;
                r++;
            }
            ws2.Row(1).Style.Font.Bold = true;
            ws2.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return File(ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"ThongKe_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
        }

        // ---------- Tính số liệu ----------
        private async Task<ThongKeVm> Tinh(DateTime? tuNgay, DateTime? denNgay, int? maLoai)
        {
            var vm = new ThongKeVm { TuNgay = tuNgay, DenNgay = denNgay, MaLoai = maLoai };

            var q = _db.BuocXuLyHoSos
                .Where(b => b.ThoiDiemHoanTat != null && b.ThoiGianXuLyGio != null);

            if (tuNgay.HasValue) q = q.Where(b => b.ThoiDiemHoanTat >= tuNgay.Value.Date);
            if (denNgay.HasValue) q = q.Where(b => b.ThoiDiemHoanTat < denNgay.Value.Date.AddDays(1));
            if (maLoai.HasValue && maLoai > 0) q = q.Where(b => b.HoSoDeNghi!.MaLoai == maLoai);

            var rows = await q.Select(b => new
            {
                b.MaBuoc,
                TenBuoc = b.BuocQuyTrinh!.TenBuoc,
                TenQT = b.BuocQuyTrinh.QuyTrinhPheDuyet!.TenQuyTrinh,
                PhienBan = b.BuocQuyTrinh.QuyTrinhPheDuyet.PhienBan,
                TenLoai = b.BuocQuyTrinh.QuyTrinhPheDuyet.LoaiDeNghi!.TenLoai,
                Gio = b.ThoiGianXuLyGio!.Value,
                b.QuaHan,
                b.MaNguoiDung,
                HoTen = b.NguoiXuLy!.HoTen
            }).ToListAsync();

            if (rows.Count > 0)
            {
                vm.TongLuot = rows.Count;
                vm.TbChung = rows.Average(x => x.Gio);
                vm.TongQuaHan = rows.Count(x => x.QuaHan);
                vm.TyLeQuaHan = vm.TongQuaHan * 100.0 / vm.TongLuot;

                vm.Buocs = rows
                    .GroupBy(x => new { x.MaBuoc, x.TenBuoc, x.TenQT, x.PhienBan, x.TenLoai })
                    .Select(g => new ThongKeBuoc
                    {
                        MaBuoc = g.Key.MaBuoc,
                        TenBuoc = g.Key.TenBuoc,
                        TenQuyTrinh = g.Key.TenQT,
                        PhienBan = g.Key.PhienBan,
                        TenLoai = g.Key.TenLoai,
                        SoLuot = g.Count(),
                        TbGio = g.Average(x => x.Gio),
                        MaxGio = g.Max(x => x.Gio),
                        SoQuaHan = g.Count(x => x.QuaHan),
                        TyLeQuaHan = g.Count(x => x.QuaHan) * 100.0 / g.Count(),
                        MauNho = g.Count() < MauNhoDuoi
                    })
                    .OrderByDescending(x => x.TbGio)
                    .ToList();
                for (int i = 0; i < vm.Buocs.Count; i++) vm.Buocs[i].Hang = i + 1;

                vm.Nguois = rows
                    .GroupBy(x => new { x.MaNguoiDung, x.HoTen })
                    .Select(g => new ThongKeNguoi
                    {
                        HoTen = g.Key.HoTen,
                        SoLuot = g.Count(),
                        TbGio = g.Average(x => x.Gio),
                        SoQuaHan = g.Count(x => x.QuaHan)
                    })
                    .OrderByDescending(x => x.TbGio)
                    .ToList();
            }

            // Số hồ sơ theo trạng thái (theo ngày tạo)
            var hs = _db.HoSoDeNghis.AsQueryable();
            if (tuNgay.HasValue) hs = hs.Where(h => h.NgayTao >= tuNgay.Value.Date);
            if (denNgay.HasValue) hs = hs.Where(h => h.NgayTao < denNgay.Value.Date.AddDays(1));
            if (maLoai.HasValue && maLoai > 0) hs = hs.Where(h => h.MaLoai == maLoai);
            vm.TheoTrangThai = await hs.GroupBy(h => h.TrangThai)
                .Select(g => new { g.Key, Dem = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Dem);

            return vm;
        }
    }
}