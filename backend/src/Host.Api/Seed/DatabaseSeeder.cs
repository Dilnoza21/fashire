using System.Text.Json;
using Fashire.Modules.AiAssistant;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Identity.Services;
using Fashire.Modules.Jobs.Domain;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Shared.Storage;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Fashire.Host.Api.Seed;

/// <summary>
/// First-run demo data: 1 admin, 2 designers (one PRO), 2 clients, 3 open orders (one "SHOSHILINCH/Top"), a few portfolio works.
/// Idempotent: does nothing if any user exists.
/// </summary>
public sealed class DatabaseSeeder(DbContext db, IFileStorage storage, FashionShowcaseSeeder showcase, SeedPhotos photos, ILogger<DatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct)
    {
        await SeedBaseAsync(ct);
        await showcase.SeedAsync(ct);
        await photos.RefreshAsync(db, ct);
    }

    private async Task SeedBaseAsync(CancellationToken ct)
    {
        if (await db.Set<User>().AnyAsync(ct)) return;
        var now = DateTime.UtcNow;

        var admin = new User { PhoneNumber = DemoAccounts.Admin, FullName = "Platforma Admin", Role = UserRole.Admin };
        var pro = new User { PhoneNumber = DemoAccounts.ProDesigner, FullName = "Madina Karimova", Role = UserRole.Designer };
        pro.DesignerProfile = new DesignerProfile
        {
            UserId = pro.Id, Specialization = "Konstruktor-modelyer, 3D (CLO3D)", City = "Toshkent",
            Bio = "8 yillik tajriba: ayollar kiyimi lekalasi, gradatsiya va CLO3D namunalar.",
            IsPro = true, ProExpiresAt = now.AddDays(30), IsPromoted = true, PromotedUntil = now.AddDays(7),
            CompletedOrdersCount = 0, SkillScore = 0,
        };
        var designer = new User { PhoneNumber = DemoAccounts.Designer, FullName = "Jasur Rahimov", Role = UserRole.Designer };
        designer.DesignerProfile = new DesignerProfile
        {
            UserId = designer.Id, Specialization = "Eskizchi, fashion illustrator", City = "Samarqand",
            Bio = "Milliy motivlar bilan zamonaviy kolleksiyalar eskizi va tech pack.",
        };
        var client = new User { PhoneNumber = DemoAccounts.Client, FullName = "\"Ipak Yo'li\" tikuv fabrikasi", Role = UserRole.Client };
        var client2 = new User { PhoneNumber = DemoAccounts.Client2, FullName = "Nafis Brend do'koni", Role = UserRole.Client };
        db.AddRange(admin, pro, designer, client, client2);

        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var tz1 = new StructuredTz("Ayollar ko'ylagi uchun lekala (S-XL)", "lekala",
            "Yozgi ayollar ko'ylagi: asosiy o'lcham M bo'yicha lekala va S, L, XL ga gradatsiya.",
            ["Lekala (M) + gradatsiya S-XL", "Tikuv ketma-ketligi bo'yicha izoh"], ["DXF", "PDF 1:1"], ["Konstruktorlik"],
            1_500_000m, 7, ["#lekala", "#ayollar", "#ko'ylak"], ["Mato turi?"], "seed");
        db.AddRange(
            new Order
            {
                ClientId = client.Id, Title = "Ayollar ko'ylagi uchun lekala (S-XL) — SHOSHILINCH",
                RawDescription = "Yozgi ayollar ko'ylagi uchun lekala kerak, M o'lcham asosida S dan XL gacha gradatsiya. 7 kunda, 1.5 mln so'm.",
                StructuredTzJson = JsonSerializer.Serialize(tz1, json), Tags = tz1.Tags.ToList(),
                BudgetAmount = 1_500_000m, DeadlineDays = 7, IsUrgentTop = true, UrgentUntil = now.AddDays(7), CreatedAt = now.AddHours(-5),
            },
            new Order
            {
                ClientId = client.Id, Title = "Maktab formasi kolleksiyasi uchun eskizlar",
                RawDescription = "O'g'il va qiz bolalar uchun maktab formasi: 6 ta model eskizi, old va orqa ko'rinish, ranglar varianti bilan.",
                Tags = ["#eskiz", "#bolalar", "#korporativ"], BudgetAmount = 2_000_000m, DeadlineDays = 10, CreatedAt = now.AddHours(-3),
            },
            new Order
            {
                ClientId = client2.Id, Title = "Erkaklar kurtkasi uchun 3D namuna va tech pack",
                RawDescription = "Kuzgi erkaklar kurtkasi: CLO3D da 3D model, render va to'liq tech pack (o'lchamlar jadvali, furnitura).",
                Tags = ["#3d", "#techpack", "#erkaklar", "#ustki-kiyim"], BudgetAmount = 3_500_000m, DeadlineDays = 14, CreatedAt = now.AddHours(-1),
            });

        await SeedPortfolioAsync(pro.Id, [("Ayollar ko'ylagi lekalasi", "#lekala", "#ayollar"), ("CLO3D palto namunasi", "#3d", "#ustki-kiyim")], ct);
        await SeedPortfolioAsync(designer.Id, [("Atlas motivli kolleksiya eskizi", "#eskiz", "#milliy")], ct);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded demo data: admin {Admin}, designers {Pro} (PRO) / {Designer}, clients {Client} / {Client2}. OTP: 12345",
            DemoAccounts.Admin, DemoAccounts.ProDesigner, DemoAccounts.Designer, DemoAccounts.Client, DemoAccounts.Client2);
    }

    private async Task SeedPortfolioAsync(Guid designerId, (string Title, string Tag1, string Tag2)[] works, CancellationToken ct)
    {
        var palette = new[] { "#e07a5f", "#3d405b", "#81b29a", "#f2cc8f" };
        for (var i = 0; i < works.Length; i++)
        {
            var w = works[i];
            var item = new PortfolioItem
            {
                DesignerId = designerId, Title = w.Title, Description = $"{w.Title} — demo ish", AiTags = [w.Tag1, w.Tag2], AiSource = "seed",
            };
            try
            {
                if (await photos.UploadAsync(designerId, item.Id, w.Title, ct) is { } photo)
                {
                    (item.ImageKey, item.ImageUrl, item.PerceptualHash) = (photo.Key, photo.Url, photo.Hash);
                    db.Add(item);
                    continue;
                }
                using var img = new Image<Rgba32>(800, 600, Color.ParseHex(palette[(i + designerId.GetHashCode()) & 3]));
                img.Mutate(x => x.Fill(Color.FromRgba(255, 255, 255, 40), new SixLabors.ImageSharp.Drawing.EllipsePolygon(400, 300, 220)));
                using var ms = new MemoryStream();
                await img.SaveAsPngAsync(ms, ct);
                ms.Position = 0;
                item.ImageKey = $"portfolio/{designerId:N}/{item.Id:N}.png";
                await storage.UploadAsync(Buckets.PublicPreviews, item.ImageKey, ms, "image/png", ct);
                item.ImageUrl = storage.GetPublicUrl(Buckets.PublicPreviews, item.ImageKey);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Seed image upload failed (MinIO down?) – portfolio item saved without image");
            }
            db.Add(item);
        }
    }
}
