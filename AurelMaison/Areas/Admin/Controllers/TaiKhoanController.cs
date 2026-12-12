using AurelMaison.Areas.Admin.Models;
using AurelMaison.Models;
using AurelMaison.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AurelMaison.Areas.Admin.Controllers;

/// <summary>users · Tài khoản &amp; phân quyền và userok · Đã lưu quyền tài khoản.</summary>
[Area("Admin")]
[Authorize(Roles = VaiTro.Admin)]
public class TaiKhoanController(QuanLyTaiKhoanService quanLy) : Controller
{
    public IActionResult Index(string? vaiTro, string? chon, string? tuKhoa) =>
        View(TaoVM(vaiTro, chon, new TaoNhanVienForm(), tuKhoa));

    [HttpPost]
    public IActionResult CapNhat(string maTK, string vaiTro, string trangThai)
    {
        var kq = quanLy.CapNhat(maTK, vaiTro, trangThai, User.MaTK());
        if (!kq.ThanhCong)
        {
            TempData["Loi"] = kq.ThongBao;
            return RedirectToAction(nameof(Index), new { chon = maTK });
        }
        return RedirectToAction(nameof(DaLuu), new { id = maTK });
    }

    [HttpPost]
    public IActionResult DatLaiMatKhau(string maTK, string matKhauTam)
    {
        var kq = quanLy.DatLaiMatKhau(maTK, matKhauTam ?? string.Empty, User.MaTK());
        TempData[kq.ThanhCong ? "ThongBao" : "Loi"] = kq.ThanhCong
            ? $"Đã đặt mật khẩu tạm cho {quanLy.LayMot(maTK)?.Email}. Hãy gửi mật khẩu cho người dùng."
            : kq.ThongBao;
        return RedirectToAction(nameof(Index), new { chon = maTK });
    }

    /// <summary>Admin đổi mật khẩu của chính mình, phải biết mật khẩu cũ.</summary>
    [HttpPost]
    public IActionResult DoiMatKhauCuaToi(string matKhauCu, string matKhauMoi, [FromServices] AuthService auth)
    {
        var maTK = User.MaTK()!;
        var kq = auth.DoiMatKhau(maTK, matKhauCu ?? string.Empty, matKhauMoi ?? string.Empty);
        TempData[kq.ThanhCong ? "ThongBao" : "Loi"] = kq.ThanhCong ? "Đã đổi mật khẩu của bạn." : kq.ThongBao;
        return RedirectToAction(nameof(Index), new { chon = maTK });
    }

    [HttpPost]
    public IActionResult SuaHoSo(string maTK, string hoTen, string? soDienThoai, string? chucVu)
    {
        var kq = quanLy.SuaHoSoNhanVien(maTK, hoTen, soDienThoai, chucVu);
        TempData[kq.ThanhCong ? "ThongBao" : "Loi"] = kq.ThanhCong ? "Đã lưu thông tin nhân viên." : kq.ThongBao;
        return RedirectToAction(nameof(Index), new { chon = maTK });
    }

    [HttpPost]
    public IActionResult TaoNhanVien(TaoNhanVienForm tao)
    {
        var kq = quanLy.TaoNhanVien(tao.HoTen ?? string.Empty, tao.Email ?? string.Empty, tao.MatKhauTam ?? string.Empty,
            tao.SoDienThoai, tao.ChucVu, tao.VaiTro);
        if (!kq.ThanhCong)
        {
            ViewData["Loi"] = kq.ThongBao;
            tao.MatKhauTam = null;
            return View("Index", TaoVM(null, null, tao, null));
        }
        return RedirectToAction(nameof(DaLuu), new { id = kq.Ma, moi = true });
    }

    public IActionResult DaLuu(string id, bool moi = false)
    {
        var tk = quanLy.LayMot(id);
        if (tk == null)
        {
            return RedirectToAction(nameof(Index));
        }
        ViewData["Moi"] = moi;
        return View(tk);
    }

    private TaiKhoanIndexVM TaoVM(string? vaiTro, string? chon, TaoNhanVienForm tao, string? tuKhoa)
    {
        var tatCa = quanLy.LayDanhSach();
        return new TaiKhoanIndexVM
        {
            DanhSach = tatCa.Where(t => string.IsNullOrEmpty(vaiTro) || t.VaiTro == vaiTro)
                .Where(t => QuanLyTaiKhoanService.Khop(t, tuKhoa))
                .ToList(),
            TuKhoa = tuKhoa,
            VaiTro = vaiTro,
            DangChon = tatCa.FirstOrDefault(t => t.MaTK == chon),
            MaTKDangDung = User.MaTK(),
            Tao = tao
        };
    }
}
