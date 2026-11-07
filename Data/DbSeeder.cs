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

        // ===================== DỮ LIỆU DEMO =====================

        public record KetQuaDemo(int SoTao, List<string> BoQua);

        // Một kiểu đề nghị mẫu. Thời gian xử lý mỗi bước = hạn của bước nhân với tỷ lệ.
        private sealed class KichBan
        {
            public string TrangThai { get; set; } = "";
            public int NgayTruoc { get; set; }
            public int K { get; set; }                                    // chỉ số bước (từ 0) nơi đề nghị dừng
            public Func<int, double> TiLe { get; set; } = _ => 0.5;       // tỷ lệ so với hạn ở bước i
            public double ChoTiLe { get; set; } = 0.3;                    // với Chờ duyệt: đã chờ bằng hạn nhân tỷ lệ này
            public string? YKien { get; set; }
        }

        private static List<KichBan> DanhSachKichBan() => new()
        {
            new() { TrangThai = TrangThaiHoSo.DaDuyet,     NgayTruoc = 30, TiLe = i => 0.30 + 0.20 * i },
            new() { TrangThai = TrangThaiHoSo.DaDuyet,     NgayTruoc = 22, TiLe = i => 0.50 + 0.40 * i },
            new() { TrangThai = TrangThaiHoSo.DaDuyet,     NgayTruoc = 14, TiLe = i => 0.60 + 0.70 * i },
            new() { TrangThai = TrangThaiHoSo.DaTuChoi,    NgayTruoc = 12, K = 1, TiLe = i => 0.40 + 0.30 * i, YKien = "Chưa đủ căn cứ, vui lòng xem xét lại" },
            new() { TrangThai = TrangThaiHoSo.ChoChinhSua, NgayTruoc = 6,  K = 0, TiLe = i => 0.50, YKien = "Vui lòng bổ sung thông tin chi tiết hơn" },
            new() { TrangThai = TrangThaiHoSo.ChoDuyet,    K = 1, ChoTiLe = 0.35 },
            new() { TrangThai = TrangThaiHoSo.ChoDuyet,    K = 0, ChoTiLe = 1.60 },
            new() { TrangThai = TrangThaiHoSo.Nhap,        NgayTruoc = 2 },
            new() { TrangThai = TrangThaiHoSo.DaHuy,       NgayTruoc = 10 },
        };

        private static string TienTo(string? maKT)
        {
            switch (maKT)
            {
                case "NGHI_PHEP": return "NP";
                case "CONG_TAC": return "CT";
                case "HOAT_DONG": return "HD";
            }
            var chu = new string((maKT ?? "").Where(char.IsLetter).Take(2).ToArray()).ToUpper();
            return chu.Length == 2 ? chu : "DN";
        }

        private static string NoiDungMau(string? maKT, int stt, string tenLoai)
        {
            string[]? ds = maKT switch
            {
                "NGHI_PHEP" => new[] { "Xin nghỉ phép việc gia đình", "Xin nghỉ phép khám sức khỏe", "Xin nghỉ phép du lịch cùng gia đình",
                    "Xin nghỉ phép dịp cao điểm", "Xin nghỉ phép đi hội thảo", "Xin nghỉ phép giải quyết việc cá nhân",
                    "Xin nghỉ phép tham dự lễ cưới", "Nghỉ phép (chưa gửi)", "Nghỉ phép (đã hủy)" },
                "CONG_TAC" => new[] { "Đi công tác gặp khách hàng", "Công tác khảo sát địa điểm triển khai", "Công tác tham dự hội nghị",
                    "Công tác đàm phán hợp đồng", "Công tác huấn luyện chi nhánh", "Công tác bàn giao thiết bị",
                    "Công tác kiểm tra tiến độ dự án", "Công tác (chưa gửi)", "Công tác (đã hủy)" },
                "HOAT_DONG" => new[] { "Tổ chức team building", "Tổ chức tiệc cuối năm", "Tổ chức hội thao nội bộ",
                    "Tổ chức buổi chia sẻ chuyên môn", "Tổ chức hội nghị khách hàng", "Tổ chức khóa đào tạo kỹ năng",
                    "Tổ chức ngày hội gia đình", "Hoạt động (chưa gửi)", "Hoạt động (đã hủy)" },
                _ => null
            };
            return ds != null ? ds[stt % ds.Length] : $"{tenLoai}: đề nghị mẫu số {stt + 1}";
        }

        private static HoSoDeNghi DungHoSo(DateTime now, LoaiDeNghi loai, QuyTrinhPheDuyet qt, List<BuocQuyTrinh> cacBuoc,
            NguoiDung nd, KichBan kb, string soHoSo, string noiDung)
        {
            int n = cacBuoc.Count;
            int k = Math.Min(kb.K, n - 1);

            // Số bước đã xử lý xong
            int soXong = kb.TrangThai switch
            {
                TrangThaiHoSo.DaDuyet => n,
                TrangThaiHoSo.DaTuChoi => k + 1,
                TrangThaiHoSo.ChoChinhSua => k + 1,
                TrangThaiHoSo.ChoDuyet => k,
                _ => 0
            };

            double Han(int i) => cacBuoc[i].ThoiHanXuLyGio;
            var gio = new double[soXong];
            for (int i = 0; i < soXong; i++)
                gio[i] = Math.Round(Math.Max(0.5, Han(i) * kb.TiLe(i)), 2);

            var nhan = new DateTime[soXong];
            var xong = new DateTime[soXong];
            DateTime tGui;
            DateTime nhanMo = now;

            if (kb.TrangThai == TrangThaiHoSo.Nhap || kb.TrangThai == TrangThaiHoSo.DaHuy)
            {
                tGui = now.AddDays(-kb.NgayTruoc);
            }
            else
            {
                if (kb.TrangThai == TrangThaiHoSo.ChoDuyet)
                    nhanMo = now.AddHours(-Math.Max(0.25, Han(k) * kb.ChoTiLe));

                // Dựng mốc thời gian ngược từ mốc cuối
                DateTime cuoi = kb.TrangThai == TrangThaiHoSo.ChoDuyet ? nhanMo : now.AddDays(-kb.NgayTruoc);
                for (int i = soXong - 1; i >= 0; i--)
                {
                    xong[i] = cuoi;
                    nhan[i] = cuoi.AddHours(-gio[i]);
                    cuoi = nhan[i];
                }
                tGui = cuoi;
            }

            var ngayTao = kb.TrangThai == TrangThaiHoSo.Nhap ? tGui : tGui.AddHours(-1);
            bool nghiPhep = loai.MaKyThuat == "NGHI_PHEP";
            bool congTac = loai.MaKyThuat == "CONG_TAC";

            var h = new HoSoDeNghi
            {
                SoHoSo = soHoSo,
                MaLoai = loai.MaLoai,
                MaNguoiDung = nd.MaNguoiDung,
                TrangThai = kb.TrangThai,
                NoiDung = noiDung,
                NgayTao = ngayTao,
                NgayBatDau = ngayTao.Date.AddDays(7),
                NgayKetThuc = ngayTao.Date.AddDays(nghiPhep ? 8 : 9),
                DiaDiem = nghiPhep ? null : (congTac ? "Đà Nẵng" : "Hội trường A"),
                KinhPhi = nghiPhep ? (double?)null : (congTac ? (double?)6000000 : (double?)25000000)
            };

            void Ls(int maNguoi, DateTime tg, string text) =>
                h.LichSuXuLys.Add(new LichSuXuLy { MaNguoiDung = maNguoi, ThoiDiem = tg, NoiDung = text });

            Ls(nd.MaNguoiDung, ngayTao, "Tạo đề nghị (nháp)");
            if (kb.TrangThai == TrangThaiHoSo.Nhap) return h;

            h.MaQuyTrinh = qt.MaQuyTrinh;
            Ls(nd.MaNguoiDung, tGui, $"Gửi đề nghị, chuyển đến bước \"{cacBuoc[0].TenBuoc}\"");

            if (kb.TrangThai == TrangThaiHoSo.DaHuy)
            {
                Ls(nd.MaNguoiDung, tGui.AddHours(2), "Hủy đề nghị");
                return h;
            }

            for (int i = 0; i < soXong; i++)
            {
                var b = cacBuoc[i];
                bool cuoiCung = i == soXong - 1;
                string kq = cuoiCung && kb.TrangThai == TrangThaiHoSo.DaTuChoi ? KetQuaXuLy.TuChoi
                          : cuoiCung && kb.TrangThai == TrangThaiHoSo.ChoChinhSua ? KetQuaXuLy.YeuCauChinhSua
                          : KetQuaXuLy.PheDuyet;
                string? yk = kq == KetQuaXuLy.PheDuyet ? null : kb.YKien;

                h.BuocXuLyHoSos.Add(new BuocXuLyHoSo
                {
                    MaBuoc = b.MaBuoc,
                    MaNguoiDung = b.MaNguoiDung,
                    ThoiDiemNhan = nhan[i],
                    HanXuLy = nhan[i].AddHours(b.ThoiHanXuLyGio),
                    ThoiDiemHoanTat = xong[i],
                    KetQua = kq,
                    YKien = yk,
                    ThoiGianXuLyGio = gio[i],
                    QuaHan = gio[i] > b.ThoiHanXuLyGio
                });

                string y = string.IsNullOrWhiteSpace(yk) ? "" : $". Ý kiến: {yk}";
                string noiLs = kq == KetQuaXuLy.PheDuyet ? $"Phê duyệt bước \"{b.TenBuoc}\"{y}"
                             : kq == KetQuaXuLy.TuChoi ? $"Từ chối đề nghị tại bước \"{b.TenBuoc}\"{y}"
                             : $"Yêu cầu chỉnh sửa tại bước \"{b.TenBuoc}\"{y}";
                Ls(b.MaNguoiDung, xong[i], noiLs);
                if (kq == KetQuaXuLy.PheDuyet && i + 1 < n)
                    Ls(b.MaNguoiDung, xong[i], $"Chuyển đến bước \"{cacBuoc[i + 1].TenBuoc}\"");
            }

            switch (kb.TrangThai)
            {
                case TrangThaiHoSo.DaDuyet:
                    h.MaBuoc = null;
                    Ls(cacBuoc[n - 1].MaNguoiDung, xong[n - 1], "Đề nghị đã được phê duyệt hoàn tất");
                    break;
                case TrangThaiHoSo.DaTuChoi:
                    h.MaBuoc = null;
                    break;
                case TrangThaiHoSo.ChoChinhSua:
                    h.MaBuoc = cacBuoc[k].MaBuoc; // giữ nguyên bước để gửi lại đúng chỗ
                    break;
                case TrangThaiHoSo.ChoDuyet:
                    h.MaBuoc = cacBuoc[k].MaBuoc;
                    h.BuocXuLyHoSos.Add(new BuocXuLyHoSo
                    {
                        MaBuoc = cacBuoc[k].MaBuoc,
                        MaNguoiDung = cacBuoc[k].MaNguoiDung,
                        ThoiDiemNhan = nhanMo,
                        HanXuLy = nhanMo.AddHours(cacBuoc[k].ThoiHanXuLyGio)
                    });
                    break;
            }
            return h;
        }

        // Xóa toàn bộ đề nghị và dữ liệu liên quan (giữ nguyên người dùng, loại, quy trình)
        public static async Task XoaHoSoAsync(ApplicationDbContext db)
        {
            await db.LichSuXuLys.ExecuteDeleteAsync();
            await db.BuocXuLyHoSos.ExecuteDeleteAsync();
            var tepIds = await db.DeNghiDinhKems.Select(x => x.MaTep).ToListAsync();
            await db.DeNghiDinhKems.ExecuteDeleteAsync();
            if (tepIds.Count > 0)
                await db.TepDinhKems.Where(t => tepIds.Contains(t.MaTep)).ExecuteDeleteAsync();
            await db.HoSoDeNghis.ExecuteDeleteAsync();
        }

        // Nạp đề nghị mẫu theo đúng cấu trúc hiện có của hệ thống. Không throw khi thiếu dữ liệu, chỉ trả về lý do.
        public static KetQuaDemo SeedDemo(ApplicationDbContext db)
        {
            var boQua = new List<string>();
            if (db.HoSoDeNghis.Any())
                return new KetQuaDemo(0, new List<string> { "Hệ thống đang có đề nghị, cần xóa trước khi nạp demo." });

            var now = DateTime.Now;

            // Người có thể làm người đề nghị: đang hoạt động và có vai trò Người đề nghị
            var ungVien = db.NguoiDungs
                .Include(u => u.NguoiDungVaiTros).ThenInclude(r => r.VaiTro)
                .Where(u => u.TrangThai)
                .ToList()
                .Where(u => u.NguoiDungVaiTros.Any(r => r.VaiTro != null && r.VaiTro.TenVaiTro == TenVaiTro.NguoiDeNghi))
                .OrderBy(u => u.TenDangNhap.StartsWith("nhanvien") ? 0 : 1).ThenBy(u => u.MaNguoiDung)
                .ToList();
            if (ungVien.Count == 0)
                return new KetQuaDemo(0, new List<string> { "Chưa có tài khoản nào đang hoạt động có vai trò Người đề nghị." });

            var demSo = new Dictionary<string, int>();
            string SinhSo(string tienTo)
            {
                demSo[tienTo] = demSo.GetValueOrDefault(tienTo) + 1;
                return $"{tienTo}-{now.Year}-{demSo[tienTo]:D4}";
            }

            int tong = 0, soLoai = 0;
            foreach (var loai in db.LoaiDeNghis.OrderBy(l => l.MaLoai).ToList())
            {
                if (soLoai >= 4) break;

                // Ưu tiên quy trình đang áp dụng, mới nhất
                var qt = db.QuyTrinhPheDuyets.Include(q => q.BuocQuyTrinhs)
                    .Where(q => q.MaLoai == loai.MaLoai)
                    .OrderByDescending(q => q.TrangThaiApDung).ThenByDescending(q => q.PhienBan)
                    .FirstOrDefault();
                if (qt == null || qt.BuocQuyTrinhs.Count == 0)
                {
                    boQua.Add($"Bỏ qua loại \"{loai.TenLoai}\" vì chưa có quy trình có bước.");
                    continue;
                }

                var cacBuoc = qt.BuocQuyTrinhs.OrderBy(b => b.ThuTuBuoc).ToList();
                var nguoiDuyet = cacBuoc.Select(b => b.MaNguoiDung).ToHashSet();
                var nguoiTao = ungVien.Where(u => !nguoiDuyet.Contains(u.MaNguoiDung)).ToList();
                if (nguoiTao.Count == 0)
                {
                    boQua.Add($"Bỏ qua loại \"{loai.TenLoai}\" vì mọi người đề nghị đều là người duyệt của quy trình.");
                    continue;
                }

                soLoai++;
                string tienTo = TienTo(loai.MaKyThuat);
                var kichBans = DanhSachKichBan();
                for (int s = 0; s < kichBans.Count; s++)
                {
                    var nd = nguoiTao[s % nguoiTao.Count];
                    db.HoSoDeNghis.Add(DungHoSo(now, loai, qt, cacBuoc, nd, kichBans[s],
                        SinhSo(tienTo), NoiDungMau(loai.MaKyThuat, s, loai.TenLoai)));
                    tong++;
                }
            }

            if (tong > 0) db.SaveChanges();
            else if (boQua.Count == 0) boQua.Add("Chưa có loại đề nghị nào.");
            return new KetQuaDemo(tong, boQua);
        }
    }
}