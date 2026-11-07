using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InternalRequest_Management.Data;
using InternalRequest_Management.Models;

namespace InternalRequest_Management.Controllers
{
    [Authorize(Roles = TenVaiTro.QuanTriVien)]
    public class DemoController : Controller
    {
        private readonly ApplicationDbContext _db;

        public DemoController(ApplicationDbContext db)
        {
            _db = db;
        }

        private static string Gon(IEnumerable<string> ds)
        {
            var s = string.Join(" ", ds.Take(3));
            return s.Length > 500 ? s.Substring(0, 500) + "…" : s;
        }

        // Xóa đề nghị hiện có rồi nạp bộ mẫu. Có lỗi thì hoàn tác, giữ nguyên dữ liệu cũ.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> NapDuLieu()
        {
            try
            {
                await using var tran = await _db.Database.BeginTransactionAsync();
                await DbSeeder.XoaHoSoAsync(_db);
                var kq = DbSeeder.SeedDemo(_db);

                if (kq.SoTao == 0)
                {
                    await tran.RollbackAsync();
                    TempData["Loi"] = "Không nạp được dữ liệu demo, dữ liệu hiện có được giữ nguyên. " + Gon(kq.BoQua);
                    return RedirectToAction("Index", "Home");
                }

                await tran.CommitAsync();
                TempData["ThongBao"] = $"Đã nạp {kq.SoTao} đề nghị mẫu. Các đề nghị trước đó đã bị xóa."
                    + (kq.BoQua.Count > 0 ? " Lưu ý: " + Gon(kq.BoQua) : "");
            }
            catch (Exception ex)
            {
                _db.ChangeTracker.Clear();
                var goc = ex.GetBaseException().Message;
                if (goc.Length > 400) goc = goc.Substring(0, 400) + "…";
                TempData["Loi"] = "Nạp dữ liệu demo không thành công, dữ liệu hiện có được giữ nguyên. Chi tiết: " + goc;
            }
            return RedirectToAction("Index", "Home");
        }

        // Chỉ xóa đề nghị, không nạp lại
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaDeNghi()
        {
            try
            {
                await using var tran = await _db.Database.BeginTransactionAsync();
                await DbSeeder.XoaHoSoAsync(_db);
                await tran.CommitAsync();
                TempData["ThongBao"] = "Đã xóa toàn bộ đề nghị.";
            }
            catch (Exception ex)
            {
                var goc = ex.GetBaseException().Message;
                if (goc.Length > 400) goc = goc.Substring(0, 400) + "…";
                TempData["Loi"] = "Xóa đề nghị không thành công. Chi tiết: " + goc;
            }
            return RedirectToAction("Index", "Home");
        }
    }
}