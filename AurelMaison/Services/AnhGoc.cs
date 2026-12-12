using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Text.Unicode;

namespace AurelMaison.Services;

/// <summary>Một ảnh góc. Ten, TacGia, GiayPhep, Nguon đều không bắt buộc.</summary>
public sealed record AnhMau(string Tep, string Src, string? Ten, string? TacGia, string? GiayPhep, string? Nguon);

/// <summary>
/// Ảnh chụp nhiều góc của một mẫu: wwwroot/images/goc/{MaMau}/*.jpg|png|webp.
/// thong-tin.json cùng thư mục giữ thứ tự hiển thị, tên ảnh và nguồn ảnh; ảnh chưa có trong đó xếp sau, theo tên file.
/// </summary>
public static class AnhGoc
{
    public const int SoAnhToiDa = 12;

    private static readonly string[] Duoi = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly Regex MaHopLe = new(@"^DH\d{3,}$", RegexOptions.Compiled);
    private static readonly object Khoa = new();
    private static readonly JsonSerializerOptions Kieu = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    private sealed record ThongTin(string Tep, string? Ten, string? TacGia, string? GiayPhep, string? Nguon);

    /// <summary>Mảng JSON [{src, ten, ghi, nguon}] cho trang khách; "[]" khi mẫu chưa có ảnh góc.</summary>
    public static string DanhSach(string webRoot, string maMau) =>
        JsonSerializer.Serialize(Lay(webRoot, maMau).Select((a, i) => new
        {
            a.Src,
            Ten = a.Ten ?? $"Góc {i + 1}",
            Ghi = string.Join(" · ", new[] { a.TacGia, a.GiayPhep }.Where(s => !string.IsNullOrWhiteSpace(s))),
            a.Nguon
        }), new JsonSerializerOptions(JsonSerializerDefaults.Web));

    public static List<AnhMau> Lay(string webRoot, string maMau)
    {
        var thuMuc = ThuMuc(webRoot, maMau);
        if (thuMuc == null || !Directory.Exists(thuMuc)) return [];

        var thongTin = DocThongTin(thuMuc);
        return Directory.EnumerateFiles(thuMuc)
            .Where(f => Duoi.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .Select(f => Path.GetFileName(f))
            .Select(tep => (Tep: tep, ViTri: thongTin.FindIndex(x => x.Tep == tep)))
            .OrderBy(x => x.ViTri < 0 ? int.MaxValue : x.ViTri)
            .ThenBy(x => x.Tep, StringComparer.OrdinalIgnoreCase)
            .Select(x =>
            {
                var t = x.ViTri < 0 ? null : thongTin[x.ViTri];
                return new AnhMau(x.Tep, $"/images/goc/{maMau}/{Uri.EscapeDataString(x.Tep)}",
                    t?.Ten, t?.TacGia, t?.GiayPhep, t?.Nguon);
            })
            .ToList();
    }

    /// <summary>Lưu ảnh mới vào cuối danh sách. Trả null khi xong, ngược lại là câu báo lỗi.</summary>
    public static string? Them(string webRoot, string maMau, byte[] noiDung)
    {
        var duoi = DuoiTheoNoiDung(noiDung);
        if (duoi == null) return "Ảnh phải là file JPG, PNG hoặc WEBP.";
        var thuMuc = ThuMuc(webRoot, maMau);
        if (thuMuc == null) return "Mã mẫu không hợp lệ.";

        lock (Khoa)
        {
            var ds = Lay(webRoot, maMau);
            if (ds.Count >= SoAnhToiDa) return $"Mỗi mẫu tối đa {SoAnhToiDa} ảnh góc.";
            Directory.CreateDirectory(thuMuc);
            var tep = $"anh_{DateTime.Now:yyyyMMddHHmmssfff}_{Guid.NewGuid().ToString("N")[..4]}{duoi}";
            File.WriteAllBytes(Path.Combine(thuMuc, tep), noiDung);
            ds.Add(new AnhMau(tep, string.Empty, null, null, null, null));
            Ghi(thuMuc, ds);
        }
        return null;
    }

    public static bool Xoa(string webRoot, string maMau, string tep) => SuaDanhSach(webRoot, maMau, tep, (thuMuc, ds, i) =>
    {
        File.Delete(Path.Combine(thuMuc, ds[i].Tep));
        ds.RemoveAt(i);
    });

    /// <summary>buoc = -1 đưa ảnh lên trước, 1 đưa ra sau.</summary>
    public static bool DoiCho(string webRoot, string maMau, string tep, int buoc) => SuaDanhSach(webRoot, maMau, tep, (_, ds, i) =>
    {
        var j = i + Math.Sign(buoc);
        if (j >= 0 && j < ds.Count) (ds[i], ds[j]) = (ds[j], ds[i]);
    });

    public static bool DatTen(string webRoot, string maMau, string tep, string? ten) => SuaDanhSach(webRoot, maMau, tep, (_, ds, i) =>
    {
        ten = ten?.Trim();
        ds[i] = ds[i] with { Ten = string.IsNullOrEmpty(ten) ? null : ten[..Math.Min(ten.Length, 60)] };
    });

    /// <summary>Đuôi file suy từ vài byte đầu, không tin tên file do trình duyệt gửi lên.</summary>
    public static string? DuoiTheoNoiDung(ReadOnlySpan<byte> dau)
    {
        if (dau.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return ".jpg";
        if (dau.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 })) return ".png";
        if (dau.Length > 12 && dau.StartsWith("RIFF"u8) && dau[8..].StartsWith("WEBP"u8)) return ".webp";
        return null;
    }

    // Tên file chỉ được nhận khi nằm trong danh sách đang có, nên không trỏ ra ngoài thư mục được.
    private static bool SuaDanhSach(string webRoot, string maMau, string tep, Action<string, List<AnhMau>, int> sua)
    {
        var thuMuc = ThuMuc(webRoot, maMau);
        if (thuMuc == null) return false;
        lock (Khoa)
        {
            var ds = Lay(webRoot, maMau);
            var i = ds.FindIndex(a => a.Tep == tep);
            if (i < 0) return false;
            sua(thuMuc, ds, i);
            Ghi(thuMuc, ds);
        }
        return true;
    }

    private static string? ThuMuc(string webRoot, string maMau) =>
        MaHopLe.IsMatch(maMau ?? string.Empty) ? Path.Combine(webRoot, "images", "goc", maMau!) : null;

    private static List<ThongTin> DocThongTin(string thuMuc)
    {
        var tep = Path.Combine(thuMuc, "thong-tin.json");
        if (!File.Exists(tep)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<ThongTin>>(File.ReadAllText(tep), Kieu) ?? [];
        }
        catch (JsonException)
        {
            return []; // file sửa tay bị lỗi thì vẫn hiện được ảnh
        }
    }

    private static void Ghi(string thuMuc, List<AnhMau> ds)
    {
        var tep = Path.Combine(thuMuc, "thong-tin.json");
        File.WriteAllText(tep + ".tmp",
            JsonSerializer.Serialize(ds.Select(a => new ThongTin(a.Tep, a.Ten, a.TacGia, a.GiayPhep, a.Nguon)), Kieu));
        File.Move(tep + ".tmp", tep, overwrite: true);
    }
}
