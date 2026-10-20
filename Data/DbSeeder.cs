using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using InternalRequest_Management.Models;

namespace InternalRequest_Management.Data
{
    public static class DbSeeder
    {
        public static void Seed(ApplicationDbContext db)
        {
            if (db.VaiTros.Any()) return; // đã có dữ liệu thì bỏ qua

            var hasher = new PasswordHasher<NguoiDung>();
            const string matKhauMau = "123";

            // 1. Vai trò
            var vtDeNghi = new VaiTro { TenVaiTro = TenVaiTro.NguoiDeNghi };
            var vtPheDuyet = new VaiTro { TenVaiTro = TenVaiTro.NguoiPheDuyet };
            var vtQuanTri = new VaiTro { TenVaiTro = TenVaiTro.QuanTriVien };
            db.VaiTros.AddRange(vtDeNghi, vtPheDuyet, vtQuanTri);

            // 2. Phòng ban, chức danh
            var pbGiamDoc = new PhongBan { TenPhongBan = "Ban Giám đốc" };
            var pbKyThuat = new PhongBan { TenPhongBan = "Phòng Kỹ thuật", PhongBanCapTren = pbGiamDoc };
            var pbHanhChinh = new PhongBan { TenPhongBan = "Phòng Hành chính - Nhân sự", PhongBanCapTren = pbGiamDoc };
            db.PhongBans.AddRange(pbGiamDoc, pbKyThuat, pbHanhChinh);

            var cdNhanVien = new ChucDanh { TenChucDanh = "Nhân viên" };
            var cdTruongPhong = new ChucDanh { TenChucDanh = "Trưởng phòng" };
            var cdGiamDoc = new ChucDanh { TenChucDanh = "Giám đốc" };
            db.ChucDanhs.AddRange(cdNhanVien, cdTruongPhong, cdGiamDoc);

            // 3. Người dùng (mật khẩu chung: 123, được băm trước khi lưu)
            NguoiDung Tao(string tenDN, string hoTen, string email, PhongBan pb, ChucDanh cd,
              NguoiDung? quanLy, params VaiTro[] cacVaiTro)
            {
                var u = new NguoiDung
                {
                    TenDangNhap = tenDN,
                    HoTen = hoTen,
                    Email = email,
                    PhongBan = pb,
                    ChucDanh = cd,
                    NguoiQuanLy = quanLy,
                    TrangThai = true
                };
                u.MatKhau = hasher.HashPassword(u, matKhauMau);
                foreach (var vt in cacVaiTro)
                    u.NguoiDungVaiTros.Add(new NguoiDungVaiTro { VaiTro = vt });
                db.NguoiDungs.Add(u);
                return u;
            }

            var admin = Tao("admin", "Quản trị hệ thống", "admin@congty.vn", pbHanhChinh, cdTruongPhong, null, vtQuanTri);
            var giamDoc = Tao("giamdoc", "Giám đốc", "giamdoc@congty.vn", pbGiamDoc, cdGiamDoc, null, vtPheDuyet, vtDeNghi);
            var truongPhong = Tao("truongphong", "Trưởng phòng Kỹ thuật", "truongphong@congty.vn", pbKyThuat, cdTruongPhong, giamDoc, vtPheDuyet, vtDeNghi);
            var nhanVien = Tao("nhanvien", "Nhân viên A", "nhanvien@congty.vn", pbKyThuat, cdNhanVien, truongPhong, vtDeNghi);
            var nhanVien2 = Tao("nhanvien2", "Nhân viên B", "nhanvien2@congty.vn", pbKyThuat, cdNhanVien, truongPhong, vtDeNghi);

            // 4. Loại đề nghị
            var loaiNghiPhep = new LoaiDeNghi { TenLoai = "Nghỉ phép", MaKyThuat = "NGHI_PHEP" };
            var loaiCongTac = new LoaiDeNghi { TenLoai = "Công tác", MaKyThuat = "CONG_TAC" };
            var loaiHoatDong = new LoaiDeNghi { TenLoai = "Tổ chức hoạt động", MaKyThuat = "HOAT_DONG" };
            db.LoaiDeNghis.AddRange(loaiNghiPhep, loaiCongTac, loaiHoatDong);

            // 5. Quy trình phê duyệt mẫu
            var qtNghiPhep = new QuyTrinhPheDuyet { TenQuyTrinh = "Duyệt nghỉ phép (1 cấp)", LoaiDeNghi = loaiNghiPhep };
            qtNghiPhep.BuocQuyTrinhs.Add(new BuocQuyTrinh { TenBuoc = "Trưởng phòng duyệt", ThuTuBuoc = 1, ThoiHanXuLyGio = 24, NguoiXuLy = truongPhong });

            var qtCongTac = new QuyTrinhPheDuyet { TenQuyTrinh = "Duyệt công tác (2 cấp)", LoaiDeNghi = loaiCongTac };
            qtCongTac.BuocQuyTrinhs.Add(new BuocQuyTrinh { TenBuoc = "Trưởng phòng duyệt", ThuTuBuoc = 1, ThoiHanXuLyGio = 24, NguoiXuLy = truongPhong });
            qtCongTac.BuocQuyTrinhs.Add(new BuocQuyTrinh { TenBuoc = "Giám đốc duyệt", ThuTuBuoc = 2, ThoiHanXuLyGio = 48, NguoiXuLy = giamDoc });

            var qtHoatDong = new QuyTrinhPheDuyet { TenQuyTrinh = "Duyệt tổ chức hoạt động (2 cấp)", LoaiDeNghi = loaiHoatDong };
            qtHoatDong.BuocQuyTrinhs.Add(new BuocQuyTrinh { TenBuoc = "Trưởng phòng thẩm định", ThuTuBuoc = 1, ThoiHanXuLyGio = 24, NguoiXuLy = truongPhong });
            qtHoatDong.BuocQuyTrinhs.Add(new BuocQuyTrinh { TenBuoc = "Giám đốc duyệt kinh phí", ThuTuBuoc = 2, ThoiHanXuLyGio = 48, NguoiXuLy = giamDoc });

            db.QuyTrinhPheDuyets.AddRange(qtNghiPhep, qtCongTac, qtHoatDong);

            db.SaveChanges();
        }

        // Gán thêm vai trò "Người đề nghị" cho trưởng phòng và giám đốc (chạy an toàn nhiều lần)
        public static void BoSungVaiTro(ApplicationDbContext db)
        {
            var vtDeNghi = db.VaiTros.FirstOrDefault(v => v.TenVaiTro == TenVaiTro.NguoiDeNghi);
            if (vtDeNghi == null) return;

            foreach (var tenDN in new[] { "truongphong", "giamdoc" })
            {
                var u = db.NguoiDungs
                    .Include(x => x.NguoiDungVaiTros)
                    .FirstOrDefault(x => x.TenDangNhap == tenDN);

                if (u != null && !u.NguoiDungVaiTros.Any(r => r.MaVaiTro == vtDeNghi.MaVaiTro))
                    u.NguoiDungVaiTros.Add(new NguoiDungVaiTro { MaVaiTro = vtDeNghi.MaVaiTro });
            }
            db.SaveChanges();
        }
    }
}