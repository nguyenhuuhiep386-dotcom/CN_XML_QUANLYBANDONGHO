using AurelMaison.Areas.Admin.Models;
using AurelMaison.Models;
using AurelMaison.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AurelMaison.Areas.Admin.Controllers;

/// <summary>xmldata · Dữ liệu XML: kiểm tra toàn bộ, thử XSD, XML ↔ SQL, sao lưu / phục hồi, đối chiếu.</summary>
[Area("Admin")]
[Authorize(Roles = VaiTro.Admin)]
public class DuLieuController(DongBoService dongBo, BaoCaoService baoCao) : Controller
{
    private const long DungLuongFileToiDa = 5 * 1024 * 1024;

    public IActionResult Index(string? doiChieu, string? tab)
    {
        var vm = TaoVM(!string.IsNullOrEmpty(doiChieu) ? "sql" : tab is "sql" or "saoluu" ? tab : "kiemtra");
        if (!string.IsNullOrEmpty(doiChieu))
        {
            vm.TenBanXuat = doiChieu;
            vm.DoiChieu = dongBo.DoiChieu(doiChieu);
        }
        return View(vm);
    }

    [HttpPost]
    public IActionResult KiemTra()
    {
        var vm = TaoVM("kiemtra");
        vm.KiemTra = dongBo.KiemTraToanBo();
        return View("Index", vm);
    }

    [HttpPost]
    [RequestSizeLimit(DungLuongFileToiDa + 1024 * 1024)]
    public IActionResult KiemTraFile(string tenBang, IFormFile? file)
    {
        var vm = TaoVM("kiemtra");
        vm.TenBangThu = tenBang;
        if (file is not { Length: > 0 })
        {
            TempData["Loi"] = "Chọn một file XML để kiểm tra.";
            return RedirectToAction(nameof(Index), new { tab = "kiemtra" });
        }
        if (file.Length > DungLuongFileToiDa)
        {
            TempData["Loi"] = "File tối đa 5 MB.";
            return RedirectToAction(nameof(Index), new { tab = "kiemtra" });
        }
        vm.TenFileThu = file.FileName;
        using var luong = file.OpenReadStream();
        vm.KiemTraFile = dongBo.KiemTraFile(tenBang, luong);
        return View("Index", vm);
    }

    [HttpPost]
    public IActionResult SaoLuu()
    {
        var kq = dongBo.SaoLuu();
        TempData[kq.ThanhCong ? "ThongBao" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(Index), new { tab = "saoluu" });
    }

    [HttpPost]
    public IActionResult PhucHoi(string ten, bool xacNhan)
    {
        if (!xacNhan)
        {
            TempData["Loi"] = "Đánh dấu ô xác nhận trước khi phục hồi.";
            return RedirectToAction(nameof(Index), new { tab = "saoluu" });
        }
        var kq = dongBo.PhucHoi(ten);
        TempData[kq.ThanhCong ? "ThongBao" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(Index), new { tab = "saoluu" });
    }

    [HttpPost]
    public IActionResult XmlVaoSql()
    {
        var vm = TaoVM("sql");
        vm.DongBo = dongBo.XmlVaoSql();
        if (vm.DongBo.ThanhCong)
        {
            SoDoanhThu(vm);
        }
        vm.SaoLuu = dongBo.LayDanhSachSaoLuu();
        return View("Index", vm);
    }

    [HttpPost]
    public IActionResult SqlRaXml(bool khoiTao, bool xacNhan)
    {
        if (khoiTao && !xacNhan)
        {
            TempData["Loi"] = "Khởi tạo sẽ ghi đè toàn bộ XML đang chạy: đánh dấu ô xác nhận trước.";
            return RedirectToAction(nameof(Index), new { tab = "sql" });
        }
        var kq = dongBo.SqlRaXml(khoiTao);
        TempData[kq.ThanhCong ? "ThongBao" : "Loi"] = kq.ThongBao;
        // Kiểm tra: mở luôn bảng đối chiếu với bản vừa xuất.
        return !khoiTao && kq.ThanhCong
            ? RedirectToAction(nameof(Index), new { doiChieu = kq.Ma })
            : RedirectToAction(nameof(Index), new { tab = "sql" });
    }

    [HttpPost]
    public IActionResult DoanhThu()
    {
        var vm = TaoVM("sql");
        SoDoanhThu(vm);
        return View("Index", vm);
    }

    private DuLieuVM TaoVM(string tab) => new()
    {
        Tab = tab,
        SaoLuu = dongBo.LayDanhSachSaoLuu(),
        BanXuat = dongBo.LayDanhSachKiemTra()
    };

    private void SoDoanhThu(DuLieuVM vm)
    {
        var bc = baoCao.LapBaoCao(new DateTime(2000, 1, 1), DateTime.Today.AddYears(10));
        vm.CoSoDoanhThu = true;
        vm.SoDonXml = bc.SoDon;
        vm.DoanhThuXml = bc.DoanhThu;
        vm.DoanhThuSql = dongBo.DoanhThuSql(out var loi);
        vm.LoiSql = loi;
    }
}
