using System.Text.Json;
using Fashire.Modules.AiAssistant;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Identity.Services;
using Fashire.Modules.Jobs.Domain;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Modules.Portfolio.Imaging;
using Fashire.Shared.Storage;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Fashire.Host.Api.Seed;

/// <summary>
/// Hackathon showcase data: 6 designers with distinct fashion specialisations (outerwear pattern maker, bridal, kidswear,
/// 3D modeler, national style, sportswear), 3–4 portfolio works each with AI tags, style profiles and perceptual hashes
/// (some verified), plus the demo order "ayollar kuzgi paltosi". Idempotent: keyed by the first showcase phone, so it also
/// runs once on databases seeded before it existed.
/// </summary>
public sealed class FashionShowcaseSeeder(DbContext db, IFileStorage storage, KeywordAiAssistant keywordAi, SeedPhotos photos, ILogger<FashionShowcaseSeeder> logger)
{
    public const string OuterwearDesignerPhone = "+998900000011";

    public const string DemoOrderText =
        "Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan.";

    private sealed record Work(string Title, string Description, string[] Tags, bool Verified, StyleProfile Style);

    private sealed record Showcase(string Phone, string Name, string Specialization, string City, string Bio, decimal Rating, int Ratings,
        int Completed, bool Pro, Work[] Works);

    private static StyleProfile S(string work, string? garment, string? silhouette, string[] keywords, string[] techniques) =>
        new(work, garment, silhouette, keywords, techniques);

    private static readonly Showcase[] Designers =
    [
        new(OuterwearDesignerPhone, "Nodira Yusupova", "Ustki kiyim konstruktori: palto, kurtka, trench", "Toshkent",
            "12 yil tikuv fabrikalarida konstruktor. Ayollar va erkaklar ustki kiyimi lekalasi, gradatsiya va texnologik kartalar.",
            4.9m, 12, 14, false,
            [
                new("Ayollar kuzgi paltosi lekalasi, 42–52 gradatsiya", "Oversize palto: asosiy o'lcham 46, 42–52 gradatsiya, astar va dublerin lekalari.",
                    ["#lekala", "#konstruktor", "#ayollar", "#ustki-kiyim"], true,
                    S("lekala", "ayollar paltosi", "oversize", ["minimalizm", "tashqi kiyim estetikasi"], ["lekala konstruksiyasi", "gradatsiya"])),
                new("Trench palto texnologik kartasi", "Ayollar trench paltosi uchun to'liq texnologik karta: tikuv ketma-ketligi, choklar, furnitura.",
                    ["#techpack", "#konstruktor", "#ayollar", "#ustki-kiyim"], true,
                    S("tech-pack", "ayollar paltosi", "to'g'ri", ["klassik", "tashqi kiyim estetikasi"], ["tech pack hujjatlash", "gradatsiya"])),
                new("Erkaklar qishki kurtkasi konstruksiyasi", "Stejkali qishki kurtka, kapyushon va ichki cho'ntaklar bilan, 48–56.",
                    ["#lekala", "#erkaklar", "#ustki-kiyim"], false,
                    S("lekala", "erkaklar kurtkasi", "to'g'ri", ["kundalik (casual)", "tashqi kiyim estetikasi"], ["lekala konstruksiyasi", "stejka (kvilting)"])),
                new("Kokon palto namunasi (CLO3D tekshiruv)", "Lekala CLO3D da tekshirilgan, kokon siluetli ayollar paltosi.",
                    ["#3d", "#lekala", "#ayollar", "#ustki-kiyim"], false,
                    S("3d", "ayollar paltosi", "kokon", ["minimalizm", "avangard"], ["3D simulyatsiya (CLO3D)", "lekala konstruksiyasi"])),
            ]),
        new("+998900000012", "Gulnora Saidova", "Kelinlik va kechki ko'ylaklar dizayneri", "Samarqand",
            "Kelinlik ko'ylaklari: eskizdan tikilgan namunagacha. Fatin, gipyur va kashta bilan ishlayman.", 4.8m, 9, 11, true,
            [
                new("Fatin yubkali kelinlik ko'ylagi eskizi", "Korsetli, keng fatin yubkali kelinlik ko'ylagi, old va orqa ko'rinish.",
                    ["#eskiz", "#kelinlik", "#ayollar"], false,
                    S("eskiz", "kelinlik ko'ylagi", "A-siluet", ["romantik", "klassik"], ["drapirovka", "qo'lda chizish (illustratsiya)"])),
                new("Gipyurli kelinlik ko'ylagi — tikilgan namuna", "Mijoz uchun tikilgan namuna, gipyur yeng va kashta bezak.",
                    ["#tayyor-mahsulot", "#kelinlik", "#ayollar"], true,
                    S("tayyor-mahsulot", "kelinlik ko'ylagi", "yarim yopishgan (priталенный)", ["romantik"], ["kashtachilik", "drapirovka"])),
                new("Kashta bezakli kechki ko'ylak lekalasi", "Drapirovkali kechki ko'ylak, S–L.",
                    ["#lekala", "#ko'ylak", "#ayollar"], false,
                    S("lekala", "ayollar ko'ylagi", "yarim yopishgan (priталенный)", ["romantik", "klassik"], ["drapirovka", "kashtachilik"])),
            ]),
        new("+998900000013", "Shahlo Ergasheva", "Bolalar kiyimi va maktab formasi", "Namangan",
            "Bolalar kiyimi fabrikalari uchun maktab formasi kolleksiyalari, lekala va tech pack.", 4.7m, 7, 9, false,
            [
                new("Maktab formasi kolleksiyasi eskizlari", "O'g'il va qiz bolalar uchun 6 model, rang variantlari bilan.",
                    ["#eskiz", "#bolalar", "#korporativ"], true,
                    S("eskiz", "maktab formasi", "to'g'ri", ["ofis uslubi", "bolalarbop", "klassik"], ["qo'lda chizish (illustratsiya)"])),
                new("Bolalar kurtkasi lekalasi 98–140", "Kapyushonli demisezon kurtka, 98–140 bo'ylarga gradatsiya.",
                    ["#lekala", "#bolalar", "#ustki-kiyim"], false,
                    S("lekala", "bolalar kurtkasi", "to'g'ri", ["bolalarbop", "kundalik (casual)"], ["lekala konstruksiyasi", "gradatsiya"])),
                new("Qizlar ko'ylagi tech pack", "Paxta matodan yozgi ko'ylak: o'lchamlar jadvali, materiallar, tikuv ko'rsatmalari.",
                    ["#techpack", "#bolalar", "#ko'ylak"], false,
                    S("tech-pack", "bolalar ko'ylagi", "A-siluet", ["bolalarbop", "romantik"], ["tech pack hujjatlash"])),
            ]),
        new("+998900000014", "Timur Abdullayev", "3D modeler (CLO3D, Marvelous Designer)", "Toshkent",
            "Brendlar uchun 3D namunalar va renderlar: fizik namuna tikmasdan oldin kiyimni ko'rsatish.", 4.6m, 6, 8, true,
            [
                new("Erkaklar bomber kurtkasi 3D modeli", "CLO3D model, mato fizikasi va 4 ta render.",
                    ["#3d", "#erkaklar", "#ustki-kiyim"], true,
                    S("3d", "erkaklar kurtkasi", "oversize", ["streetwear", "tashqi kiyim estetikasi"], ["3D simulyatsiya (CLO3D)"])),
                new("Ayollar ko'ylagi 3D simulyatsiyasi", "Ipak ko'ylak drapirovkasi Marvelous Designer da.",
                    ["#3d", "#ayollar", "#ko'ylak"], false,
                    S("3d", "ayollar ko'ylagi", "keng", ["minimalizm", "romantik"], ["3D simulyatsiya (CLO3D)", "drapirovka"])),
                new("Sport kostyum 3D render", "Trikotaj sport kostyum, lookbook uchun renderlar.",
                    ["#3d", "#sport", "#trikotaj"], false,
                    S("3d", "sport kiyim", "oversize", ["sport-shik", "streetwear"], ["3D simulyatsiya (CLO3D)", "trikotaj bilan ishlash"])),
            ]),
        new("+998900000015", "Dilfuza Karimova", "Milliy uslub: atlas, adras, zardo'zi", "Buxoro",
            "Milliy matolar asosida zamonaviy kolleksiyalar: chopon, kamzul, ko'ylaklar.", 4.9m, 10, 12, false,
            [
                new("Atlas chopon eskizi", "Zamonaviy bichimdagi atlas chopon, zardo'zi bezak.",
                    ["#eskiz", "#milliy"], true,
                    S("eskiz", "chopon", "to'g'ri", ["milliy naqsh", "klassik"], ["atlas bilan ishlash", "kashtachilik"])),
                new("Adras ko'ylaklar kolleksiyasi", "5 ta model, adras va ipak kombinatsiyasi.",
                    ["#eskiz", "#milliy", "#ko'ylak", "#ayollar"], false,
                    S("eskiz", "ayollar ko'ylagi", "A-siluet", ["milliy naqsh", "romantik"], ["atlas bilan ishlash", "print va naqsh dizayni"])),
                new("Zardo'zi kashtali kamzul lekalasi", "Ayollar kamzuli, astar bilan, S–XL.",
                    ["#lekala", "#milliy", "#ayollar"], false,
                    S("lekala", "ayollar kamzuli", "yarim yopishgan (priталенный)", ["milliy naqsh"], ["kashtachilik", "lekala konstruksiyasi"])),
            ]),
        new("+998900000016", "Bekzod Nazarov", "Sport kiyim va trikotaj dizayneri", "Toshkent",
            "Sport klublari va brendlar uchun forma, xudi, leggings: print, lekala, tech pack.", 4.5m, 5, 6, false,
            [
                new("Futbol klubi formasi print dizayni", "Sublimatsiya printi, 3 rang varianti.",
                    ["#print", "#sport", "#korporativ"], true,
                    S("eskiz", "sport kiyim", "to'g'ri", ["sport-shik"], ["print va naqsh dizayni"])),
                new("Trikotaj xudi lekalasi", "Futer matodan oversize xudi, S–XXL.",
                    ["#lekala", "#sport", "#trikotaj"], false,
                    S("lekala", "sport kiyim", "oversize", ["streetwear", "sport-shik"], ["trikotaj bilan ishlash", "lekala konstruksiyasi"])),
                new("Ayollar leggings tech pack", "O'lchamlar jadvali, choklar (flatlok), materiallar.",
                    ["#techpack", "#sport", "#ayollar"], false,
                    S("tech-pack", "sport kiyim", "yarim yopishgan (priталенный)", ["sport-shik"], ["tech pack hujjatlash", "trikotaj bilan ishlash"])),
            ]),
    ];

    public async Task SeedAsync(CancellationToken ct)
    {
        if (await db.Set<User>().AnyAsync(u => u.PhoneNumber == OuterwearDesignerPhone, ct)) return;
        var now = DateTime.UtcNow;

        foreach (var d in Designers)
        {
            var user = new User { PhoneNumber = d.Phone, FullName = d.Name, Role = UserRole.Designer };
            user.DesignerProfile = new DesignerProfile
            {
                UserId = user.Id, Specialization = d.Specialization, City = d.City, Bio = d.Bio, Rating = d.Rating, RatingCount = d.Ratings,
                CompletedOrdersCount = d.Completed, SkillScore = d.Works.Count(w => w.Verified) * 10,
                IsPro = d.Pro, ProExpiresAt = d.Pro ? now.AddDays(30) : null,
            };
            db.Add(user);
            for (var i = 0; i < d.Works.Length; i++) await AddWorkAsync(user.Id, d.Works[i], now.AddDays(-(i + 1) * 9), ct);
        }

        // Demo order for the pitch: its /matches must put the outerwear pattern maker first.
        var client = await db.Set<User>().FirstOrDefaultAsync(u => u.PhoneNumber == DemoAccounts.Client, ct);
        if (client is not null)
        {
            var tz = await keywordAi.GenerateTzAsync(DemoOrderText, ct: ct);
            db.Add(new Order
            {
                ClientId = client.Id, Title = "Ayollar kuzgi paltosi: lekala, gradatsiya va texnologik karta",
                RawDescription = DemoOrderText,
                StructuredTzJson = JsonSerializer.Serialize(tz, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                Tags = tz.Tags.ToList(), BudgetAmount = 4_500_000m, DeadlineDays = 14, CreatedAt = now.AddMinutes(-30),
            });
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded hackathon showcase: {Count} designers and the demo coat order", Designers.Length);
    }

    private async Task AddWorkAsync(Guid designerId, Work w, DateTime createdAt, CancellationToken ct)
    {
        var item = new PortfolioItem
        {
            DesignerId = designerId, Title = w.Title, Description = w.Description, AiTags = [.. w.Tags], AiSource = "seed",
            IsVerifiedWork = w.Verified, CreatedAt = createdAt,
        };
        item.SetStyle(w.Style);
        try
        {
            if (await photos.UploadAsync(designerId, item.Id, w.Title, ct) is { } photo)
            {
                (item.ImageKey, item.ImageUrl, item.PerceptualHash) = (photo.Key, photo.Url, photo.Hash);
                db.Add(item);
                return;
            }
            using var img = Render(w.Title);
            item.PerceptualHash = ImageHashService.ComputeComparable(img) is { } h ? ImageHashService.ToStored(h) : null;
            using var ms = new MemoryStream();
            await img.SaveAsPngAsync(ms, ct);
            ms.Position = 0;
            item.ImageKey = $"portfolio/{designerId:N}/{item.Id:N}.png";
            await storage.UploadAsync(Buckets.PublicPreviews, item.ImageKey, ms, "image/png", ct);
            item.ImageUrl = storage.GetPublicUrl(Buckets.PublicPreviews, item.ImageKey);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Showcase image upload failed (MinIO down?) – portfolio item saved without image");
        }
        db.Add(item);
    }

    /// <summary>Placeholder "design board": soft gradient + garment-like blocks, unique per title (so perceptual hashes differ).</summary>
    private static Image<Rgba32> Render(string title)
    {
        var seed = title.Aggregate(17, (h, c) => unchecked(h * 31 + c));
        var rnd = new Random(seed);
        Color Pick() => Color.FromRgb((byte)rnd.Next(40, 230), (byte)rnd.Next(40, 230), (byte)rnd.Next(40, 230));
        var img = new Image<Rgba32>(800, 600);
        img.Mutate(x =>
        {
            x.Fill(new LinearGradientBrush(new PointF(0, 0), new PointF(800, 600), GradientRepetitionMode.None,
                new ColorStop(0, Pick()), new ColorStop(1, Pick())));
            for (var i = 0; i < 5; i++)
                x.Fill(Pick().WithAlpha(0.85f), new RectangleF(rnd.Next(40, 560), rnd.Next(40, 380), 80 + rnd.Next(160), 80 + rnd.Next(160)));
            x.Fill(Color.White.WithAlpha(0.35f), new SixLabors.ImageSharp.Drawing.EllipsePolygon(rnd.Next(200, 600), rnd.Next(150, 450), 60 + rnd.Next(80)));
        });
        return img;
    }
}
