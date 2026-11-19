namespace InternalRequest_Management.Models
{
    // 3 nhóm đề nghị cố định, chính là cột MaKyThuat của bảng LoaiDeNghi
    public static class NhomDeNghi
    {
        public const string NghiPhep = "NGHI_PHEP";
        public const string CongTac = "CONG_TAC";
        public const string HoatDong = "HOAT_DONG";

        public static readonly string[] Ma = { NghiPhep, CongTac, HoatDong };

        public static bool LaNhomChuan(string? ma) => ma != null && Ma.Contains(ma);

        public static string Ten(string? ma) => ma switch
        {
            NghiPhep => "Nghỉ phép",
            CongTac => "Công tác",
            HoatDong => "Tổ chức hoạt động",
            _ => "Khác"
        };

        public static string Icon(string? ma) => ma switch
        {
            NghiPhep => "i-calendar",
            CongTac => "i-plane",
            HoatDong => "i-flag",
            _ => "i-tag"
        };

        public static int ThuTu(string? ma) => ma switch
        {
            NghiPhep => 0,
            CongTac => 1,
            HoatDong => 2,
            _ => 3
        };
    }
}