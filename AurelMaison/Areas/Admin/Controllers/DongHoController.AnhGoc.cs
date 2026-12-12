using AurelMaison.Services;
using Microsoft.AspNetCore.Mvc;

namespace AurelMaison.Areas.Admin.Controllers;

/// <summary>Ảnh chụp nhiều góc của từng mẫu (wwwroot/images/goc).</summary>
public partial class DongHoController
{
    private const long DungLuongNhieuAnh = 30 * 1024 * 1024;

    [HttpPost]
    [RequestSizeLimit(DungLuongNhieuAnh)]
    public async Task<IActionResult> ThemAnhGoc(string id, List<IFormFile> anh)
    {
        if (danhMuc.LayChiTiet(id) == null) return NotFound();

        var daThem = 0;
        var loi = new List<string>();
        foreach (var tep in anh.Where(a => a.Length > 0))
        {
            string? thongBao = "Ảnh tối đa 5 MB.";
            if (tep.Length <= DungLuongAnhToiDa)
            {
                using var bo = new MemoryStream();
                await tep.CopyToAsync(bo);
                thongBao = AnhGoc.Them(env.WebRootPath, id, bo.ToArray());
            }
            if (thongBao == null) daThem++;
            else loi.Add($"{Path.GetFileName(tep.FileName)}: {thongBao}");
        }

        if (daThem > 0) TempData["ThongBao"] = $"Đã thêm {daThem} ảnh góc.";
        if (loi.Count > 0) TempData["Loi"] = string.Join(" ", loi);
        else if (daThem == 0) TempData["Loi"] = "Chọn ít nhất một ảnh.";
        return VeAnhGoc(id);
    }

    [HttpPost]
    public IActionResult XoaAnhGoc(string id, string tep) =>
        KetThucAnhGoc(id, AnhGoc.Xoa(env.WebRootPath, id, tep), "Đã xóa ảnh.");

    [HttpPost]
    public IActionResult DoiChoAnhGoc(string id, string tep, int buoc) =>
        KetThucAnhGoc(id, AnhGoc.DoiCho(env.WebRootPath, id, tep, buoc), "Đã đổi thứ tự ảnh.");

    [HttpPost]
    public IActionResult DatTenAnhGoc(string id, string tep, string? ten) =>
        KetThucAnhGoc(id, AnhGoc.DatTen(env.WebRootPath, id, tep, ten), "Đã lưu tên ảnh.");

    private IActionResult KetThucAnhGoc(string id, bool thanhCong, string thongBao)
    {
        TempData[thanhCong ? "ThongBao" : "Loi"] = thanhCong ? thongBao : "Không tìm thấy ảnh.";
        return VeAnhGoc(id);
    }

    private IActionResult VeAnhGoc(string id) => RedirectToAction(nameof(Sua), "DongHo", new { id }, "anh-goc");
}
