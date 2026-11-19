using System.Text;
using InternalRequest_Management.Services;
using System.Drawing;
using OfficeOpenXml;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;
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
        private readonly GeminiService _ai;
        private readonly PhamViService _pv;

        public ThongKeController(ApplicationDbContext db, GeminiService ai, PhamViService pv)
        {
            _db = db;
            _ai = ai;
            _pv = pv;
        }

        public async Task<IActionResult> Index(DateTime? tuNgay, DateTime? denNgay, int? maLoai)
        {
            var pv = await _pv.LayAsync(User);
            var vm = await Tinh(tuNgay, denNgay, maLoai, pv);
            ViewBag.LoaiList = await _db.LoaiDeNghis.OrderBy(x => x.TenLoai).ToListAsync();
            ViewBag.PhamVi = pv.Nhan;
            return View(vm);
        }

        public async Task<IActionResult> XuatExcel(DateTime? tuNgay, DateTime? denNgay, int? maLoai)
        {
            var pv = await _pv.LayAsync(User);
            var vm = await Tinh(tuNgay, denNgay, maLoai, pv);

            string tenLoai = "Tất cả";
            if (maLoai.HasValue && maLoai > 0)
                tenLoai = (await _db.LoaiDeNghis.FindAsync(maLoai.Value))?.TenLoai ?? "Tất cả";
            string khoang = (tuNgay.HasValue || denNgay.HasValue)
                ? $"{tuNgay?.ToString("dd/MM/yyyy") ?? "đầu"} - {denNgay?.ToString("dd/MM/yyyy") ?? "nay"}"
                : "Toàn bộ thời gian";
            string[] cacTt = { TrangThaiHoSo.Nhap, TrangThaiHoSo.ChoDuyet, TrangThaiHoSo.ChoChinhSua,
                               TrangThaiHoSo.DaDuyet, TrangThaiHoSo.DaTuChoi, TrangThaiHoSo.DaHuy };

            void Dau(ExcelRange r)
            {
                r.Style.Font.Bold = true;
                r.Style.Fill.PatternType = ExcelFillStyle.Solid;
                r.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(222, 230, 240));
            }

            using var pkg = new ExcelPackage();

            // ================= Sheet 1: Tổng quan + biểu đồ =================
            var ws = pkg.Workbook.Worksheets.Add("Tổng quan");
            ws.Column(1).Width = 34;
            ws.Column(2).Width = 24;
            ws.Column(3).Width = 26;

            ws.Cells[1, 1].Value = "BÁO CÁO THỐNG KÊ THỜI GIAN XỬ LÝ";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 14;
            ws.Cells[2, 1].Value = "Phạm vi dữ liệu"; ws.Cells[2, 2].Value = pv.Nhan;
            ws.Cells[3, 1].Value = "Khoảng thời gian (ngày xử lý)"; ws.Cells[3, 2].Value = khoang;
            ws.Cells[4, 1].Value = "Loại đề nghị"; ws.Cells[4, 2].Value = tenLoai;

            ws.Cells[6, 1].Value = "Lượt xử lý"; ws.Cells[6, 2].Value = vm.TongLuot;
            ws.Cells[7, 1].Value = "Thời gian xử lý trung bình (giờ)"; ws.Cells[7, 2].Value = Math.Round(vm.TbChung, 2);
            ws.Cells[8, 1].Value = "Lượt quá hạn"; ws.Cells[8, 2].Value = vm.TongQuaHan;
            ws.Cells[9, 1].Value = "Tỷ lệ quá hạn (%)"; ws.Cells[9, 2].Value = Math.Round(vm.TyLeQuaHan, 1);
            ws.Cells[6, 1, 9, 1].Style.Font.Bold = true;

            int r = 11;
            ws.Cells[r, 1].Value = "DỮ LIỆU BIỂU ĐỒ";
            ws.Cells[r, 1].Style.Font.Bold = true;
            r++;

            // Bảng 1: bước
            ws.Cells[r, 1].Value = "Bước"; ws.Cells[r, 2].Value = "TB (giờ)"; ws.Cells[r, 3].Value = "Loại đề nghị";
            Dau(ws.Cells[r, 1, r, 3]);
            r++;
            int b1 = r;
            foreach (var b in vm.Buocs.Take(8))
            {
                ws.Cells[r, 1].Value = b.TenBuoc;
                ws.Cells[r, 2].Value = Math.Round(b.TbGio, 2);
                ws.Cells[r, 3].Value = b.TenLoai;
                r++;
            }
            int e1 = r - 1;
            r++;

            // Bảng 2: đúng hạn / quá hạn
            ws.Cells[r, 1].Value = "Tình trạng xử lý"; ws.Cells[r, 2].Value = "Số lượt";
            Dau(ws.Cells[r, 1, r, 2]);
            r++;
            int b2 = r;
            ws.Cells[r, 1].Value = "Đúng hạn"; ws.Cells[r, 2].Value = vm.TongLuot - vm.TongQuaHan; r++;
            ws.Cells[r, 1].Value = "Quá hạn"; ws.Cells[r, 2].Value = vm.TongQuaHan; r++;
            int e2 = r - 1;
            r++;

            // Bảng 3: trạng thái hồ sơ
            ws.Cells[r, 1].Value = "Trạng thái hồ sơ"; ws.Cells[r, 2].Value = "Số hồ sơ";
            Dau(ws.Cells[r, 1, r, 2]);
            r++;
            int b3 = r;
            foreach (var t in cacTt)
            {
                ws.Cells[r, 1].Value = t;
                ws.Cells[r, 2].Value = vm.TheoTrangThai.TryGetValue(t, out var soHs) ? soHs : 0;
                r++;
            }
            int e3 = r - 1;
            r++;

            // Bảng 4: người xử lý
            ws.Cells[r, 1].Value = "Người xử lý"; ws.Cells[r, 2].Value = "TB (giờ)"; ws.Cells[r, 3].Value = "Số lượt";
            Dau(ws.Cells[r, 1, r, 3]);
            r++;
            int b4 = r;
            foreach (var n in vm.Nguois.Take(8))
            {
                ws.Cells[r, 1].Value = n.HoTen;
                ws.Cells[r, 2].Value = Math.Round(n.TbGio, 2);
                ws.Cells[r, 3].Value = n.SoLuot;
                r++;
            }
            int e4 = r - 1;

            // ----- Biểu đồ 1: cột, thời gian xử lý trung bình theo bước -----
            var c1 = ws.Drawings.AddChart("chBuoc", eChartType.ColumnClustered);
            c1.Title.Text = "Thời gian xử lý trung bình theo bước (giờ)";
            c1.SetPosition(0, 0, 5, 0);
            c1.SetSize(560, 320);
            var s1 = c1.Series.Add(ws.Cells[b1, 2, e1, 2], ws.Cells[b1, 1, e1, 1]);
            s1.Header = "TB (giờ)";
            c1.Legend.Remove();
            var bar1 = c1 as ExcelBarChart;
            if (bar1 != null) bar1.DataLabel.ShowValue = true;

            // ----- Biểu đồ 2: tròn, đúng hạn / quá hạn -----
            var c2 = ws.Drawings.AddChart("chHan", eChartType.Doughnut);
            c2.Title.Text = "Tình trạng đúng hạn của các lượt xử lý";
            c2.SetPosition(0, 0, 14, 0);
            c2.SetSize(560, 320);
            var s2 = c2.Series.Add(ws.Cells[b2, 2, e2, 2], ws.Cells[b2, 1, e2, 1]);
            s2.Header = "Số lượt";
            c2.Legend.Position = eLegendPosition.Right;
            var pie2 = c2 as ExcelPieChart;
            if (pie2 != null) pie2.DataLabel.ShowPercent = true;

            // ----- Biểu đồ 3: tròn, hồ sơ theo trạng thái -----
            var c3 = ws.Drawings.AddChart("chTrangThai", eChartType.Doughnut);
            c3.Title.Text = "Số hồ sơ theo trạng thái";
            c3.SetPosition(17, 0, 5, 0);
            c3.SetSize(560, 320);
            var s3 = c3.Series.Add(ws.Cells[b3, 2, e3, 2], ws.Cells[b3, 1, e3, 1]);
            s3.Header = "Số hồ sơ";
            c3.Legend.Position = eLegendPosition.Right;
            var pie3 = c3 as ExcelPieChart;
            if (pie3 != null) pie3.DataLabel.ShowPercent = true;

            // ----- Biểu đồ 4: cột, theo người xử lý -----
            if (e4 >= b4)
            {
                var c4 = ws.Drawings.AddChart("chNguoi", eChartType.ColumnClustered);
                c4.Title.Text = "Thời gian xử lý trung bình theo người xử lý (giờ)";
                c4.SetPosition(17, 0, 14, 0);
                c4.SetSize(560, 320);
                var s4 = c4.Series.Add(ws.Cells[b4, 2, e4, 2], ws.Cells[b4, 1, e4, 1]);
                s4.Header = "TB (giờ)";
                c4.Legend.Remove();
                var bar4 = c4 as ExcelBarChart;
                if (bar4 != null) bar4.DataLabel.ShowValue = true;
            }

            // ================= Sheet 2: chi tiết theo bước =================
            var w2 = pkg.Workbook.Worksheets.Add("Theo bước");
            string[] h2 = { "Hạng", "Loại đề nghị", "Quy trình", "Phiên bản", "Bước", "Số lượt xử lý",
                            "TB (giờ)", "Lớn nhất (giờ)", "Số lượt quá hạn", "Tỷ lệ quá hạn (%)", "Ghi chú" };
            for (int c = 0; c < h2.Length; c++) w2.Cells[1, c + 1].Value = h2[c];
            Dau(w2.Cells[1, 1, 1, h2.Length]);
            int rr = 2;
            foreach (var b in vm.Buocs)
            {
                w2.Cells[rr, 1].Value = b.Hang;
                w2.Cells[rr, 2].Value = b.TenLoai;
                w2.Cells[rr, 3].Value = b.TenQuyTrinh;
                w2.Cells[rr, 4].Value = b.PhienBan;
                w2.Cells[rr, 5].Value = b.TenBuoc;
                w2.Cells[rr, 6].Value = b.SoLuot;
                w2.Cells[rr, 7].Value = Math.Round(b.TbGio, 2);
                w2.Cells[rr, 8].Value = Math.Round(b.MaxGio, 2);
                w2.Cells[rr, 9].Value = b.SoQuaHan;
                w2.Cells[rr, 10].Value = Math.Round(b.TyLeQuaHan, 1);
                w2.Cells[rr, 11].Value = b.MauNho ? "Mẫu nhỏ, chỉ tham khảo" : "";
                rr++;
            }
            double[] rong2 = { 7, 32, 34, 11, 28, 14, 11, 16, 16, 18, 26 };
            for (int c = 0; c < rong2.Length; c++) w2.Column(c + 1).Width = rong2[c];

            // ================= Sheet 3: theo người xử lý =================
            var w3 = pkg.Workbook.Worksheets.Add("Theo người xử lý");
            string[] h3 = { "Người xử lý", "Số lượt xử lý", "TB (giờ)", "Số lượt quá hạn" };
            for (int c = 0; c < h3.Length; c++) w3.Cells[1, c + 1].Value = h3[c];
            Dau(w3.Cells[1, 1, 1, h3.Length]);
            rr = 2;
            foreach (var n in vm.Nguois)
            {
                w3.Cells[rr, 1].Value = n.HoTen;
                w3.Cells[rr, 2].Value = n.SoLuot;
                w3.Cells[rr, 3].Value = Math.Round(n.TbGio, 2);
                w3.Cells[rr, 4].Value = n.SoQuaHan;
                rr++;
            }
            double[] rong3 = { 32, 15, 12, 17 };
            for (int c = 0; c < rong3.Length; c++) w3.Column(c + 1).Width = rong3[c];

            return File(pkg.GetAsByteArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"ThongKe_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
        }

        // ---------- Nhận xét bằng AI ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> NhanXet(DateTime? tuNgay, DateTime? denNgay, int? maLoai)
        {
            var pv = await _pv.LayAsync(User);
            var vm = await Tinh(tuNgay, denNgay, maLoai, pv);
            if (vm.TongLuot == 0)
                return Json(new { ok = false, text = "Chưa có dữ liệu trong khoảng thời gian đã chọn để phân tích." });

            // Hạn xử lý quy định của từng bước, để AI so sánh với thời gian thực tế
            var ids = vm.Buocs.Select(b => b.MaBuoc).ToList();
            var han = await _db.BuocQuyTrinhs
                .Where(b => ids.Contains(b.MaBuoc))
                .ToDictionaryAsync(b => b.MaBuoc, b => b.ThoiHanXuLyGio);

            // Tình hình hiện tại
            var now = DateTime.Now;
            var dangMo = _db.BuocXuLyHoSos
                .Where(b => b.ThoiDiemHoanTat == null && b.HoSoDeNghi!.TrangThai == TrangThaiHoSo.ChoDuyet);
            if (!pv.TatCa)
            {
                var trong = _db.HoSoDeNghis.TrongPhamVi(pv).Select(h => h.MaHoSo);
                dangMo = dangMo.Where(b => trong.Contains(b.MaHoSo));
            }
            int dangCho = await dangMo.CountAsync();
            int dangQuaHan = await dangMo.CountAsync(b => b.HanXuLy < now);

            string khoang = (tuNgay.HasValue || denNgay.HasValue)
                ? $"từ {tuNgay?.ToString("dd/MM/yyyy") ?? "đầu"} đến {denNgay?.ToString("dd/MM/yyyy") ?? "nay"}"
                : "toàn bộ thời gian";

            var sb = new StringBuilder();
            sb.AppendLine("Bạn là chuyên viên phân tích quy trình phê duyệt nội bộ, viết nhận xét cho người quản lý.");
            sb.AppendLine("Chỉ dựa vào số liệu bên dưới, không bịa số liệu. Trả lời bằng tiếng Việt, tối đa 200 từ, theo đúng ba phần:");
            sb.AppendLine("1) Nhận định chung: 2 câu về mức độ chậm trễ của toàn hệ thống.");
            sb.AppendLine("2) Bước cần ưu tiên: nêu bước nghẽn nhất, so thời gian thực tế với hạn quy định, tỷ lệ quá hạn. Nguyên nhân chỉ được viết dạng \"có thể do...\", không khẳng định.");
            sb.AppendLine("3) Gợi ý: 2 đến 3 hành động cụ thể (điều chỉnh hạn xử lý, bổ sung người duyệt dự phòng, nhắc việc, rút gọn bước...).");
            sb.AppendLine("Bước có ít hơn 5 lượt xử lý là mẫu nhỏ: chỉ ghi chú \"chưa đủ căn cứ kết luận\", không rút ra nhận định mạnh.");
            sb.AppendLine("Không nêu tên người, vì dữ liệu về người xử lý đã được ẩn danh.");
            sb.AppendLine();
            sb.AppendLine($"PHẠM VI: {khoang}.");
            sb.AppendLine($"PHẠM VI DỮ LIỆU: {pv.Nhan}.");
            sb.AppendLine($"TỔNG QUAN: {vm.TongLuot} lượt xử lý đã hoàn tất, thời gian trung bình {vm.TbChung:0.0} giờ, " +
                          $"{vm.TongQuaHan} lượt quá hạn ({vm.TyLeQuaHan:0.#}%).");
            sb.AppendLine($"HIỆN TẠI: {dangCho} hồ sơ đang chờ duyệt, trong đó {dangQuaHan} hồ sơ đã quá hạn.");
            sb.AppendLine();
            sb.AppendLine("CÁC BƯỚC (xếp từ chậm nhất):");
            foreach (var b in vm.Buocs.Take(8))
            {
                string hanQd = han.TryGetValue(b.MaBuoc, out var g) ? $"{g} giờ" : "không rõ";
                sb.AppendLine($"- Bước \"{b.TenBuoc}\" (loại {b.TenLoai}): {b.SoLuot} lượt, trung bình {b.TbGio:0.0} giờ, " +
                              $"lớn nhất {b.MaxGio:0.0} giờ, hạn quy định {hanQd}, quá hạn {b.SoQuaHan}/{b.SoLuot} lượt" +
                              (b.MauNho ? " [MẪU NHỎ]" : "") + ".");
            }
            sb.AppendLine();
            sb.AppendLine("NGƯỜI XỬ LÝ (ẩn danh, xếp từ chậm nhất):");
            int stt = 1;
            foreach (var n in vm.Nguois.Take(5))
            {
                sb.AppendLine($"- Người xử lý {stt++}: {n.SoLuot} lượt, trung bình {n.TbGio:0.0} giờ, quá hạn {n.SoQuaHan} lượt.");
            }

            var (text, loi) = await _ai.HoiAsync(sb.ToString(), HttpContext.RequestAborted);
            return Json(new { ok = loi == null, text = text ?? loi });
        }

        // ---------- Tính số liệu ----------
        private async Task<ThongKeVm> Tinh(DateTime? tuNgay, DateTime? denNgay, int? maLoai, PhamVi pv)
        {
            var vm = new ThongKeVm { TuNgay = tuNgay, DenNgay = denNgay, MaLoai = maLoai };

            var q = _db.BuocXuLyHoSos
                .Where(b => b.ThoiDiemHoanTat != null && b.ThoiGianXuLyGio != null);

            if (!pv.TatCa)
            {
                var trong = _db.HoSoDeNghis.TrongPhamVi(pv).Select(h => h.MaHoSo);
                q = q.Where(b => trong.Contains(b.MaHoSo));
            }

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
            var hs = _db.HoSoDeNghis.TrongPhamVi(pv);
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