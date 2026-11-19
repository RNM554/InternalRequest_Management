using System.ComponentModel.DataAnnotations;

namespace InternalRequest_Management.Models
{
    public class PhongBanVm
    {
        public int MaPhongBan { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên phòng ban")]
        [MaxLength(255)]
        [Display(Name = "Tên phòng ban")]
        public string TenPhongBan { get; set; } = string.Empty;

        [Display(Name = "Phòng ban cấp trên")]
        public int? MaPhongBanCha { get; set; }
    }

    public class PhongBanRow
    {
        public PhongBan PhongBan { get; set; } = null!;
        public int Cap { get; set; }
        public string? TenCha { get; set; }
        public int SoNguoi { get; set; }          // trực tiếp
        public int SoNguoiCaCay { get; set; }     // gồm cả phòng ban con (riêng phòng cấp cao nhất chỉ tính trực tiếp)
        public int SoNguoiHoatDong { get; set; }
        public int SoCon { get; set; }
        public int SoConHoatDong { get; set; }
    }

    // Một mục trong ô chọn phòng ban dạng cây (đã thụt dòng sẵn)
    public class PbOption
    {
        public int Ma { get; set; }
        public string Nhan { get; set; } = string.Empty;
    }

    // Một đơn vị (phòng hoặc tổ) trong trang chi tiết phòng ban
    public class PhongBanNhom
    {
        public PhongBan PhongBan { get; set; } = null!;
        public int Cap { get; set; }
        public List<NguoiDung> Truong { get; set; } = new List<NguoiDung>();
        public List<NguoiDung> ThanhVien { get; set; } = new List<NguoiDung>();
    }

    // Phòng ban trực thuộc, hiển thị ở trang chi tiết của phòng cấp cao nhất
    public class PbCon
    {
        public int Ma { get; set; }
        public string Ten { get; set; } = string.Empty;
        public int SoNguoi { get; set; }
        public bool TrangThai { get; set; }
    }

    public class PhongBanChiTietVm
    {
        public PhongBan PhongBan { get; set; } = null!;
        public string? TenCha { get; set; }
        public bool LaGoc { get; set; }
        public int TongNguoi { get; set; }
        public List<PhongBanNhom> Nhom { get; set; } = new List<PhongBanNhom>();
        public List<PbCon> ConTrucThuoc { get; set; } = new List<PbCon>();
    }

    public class ChucDanhVm
    {
        public int MaChucDanh { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên chức danh")]
        [MaxLength(255)]
        [Display(Name = "Tên chức danh")]
        public string TenChucDanh { get; set; } = string.Empty;
    }
}