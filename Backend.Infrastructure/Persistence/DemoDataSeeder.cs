using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;

/// <summary>
/// Fills an empty database with a small sample collection so a public demo
/// has something to browse on first load. Does nothing if any group exists.
/// </summary>
public static class DemoDataSeeder
{
    private sealed record SlideSeed(string Code, string Name, string Description, string? Observations = null,
        string? Stain = null, bool Published = true, int[]? Objectives = null);

    private sealed record AnnotationSeed(string Label, string? Description, double X, double Y, double Radius);

    private sealed record BoxSeed(int Number, string Name, SlideSeed[] Slides);

    private sealed record GroupSeed(string Name, BoxSeed[] Boxes);

    private const string SyntheticNotice =
        "Imágenes sintéticas, dibujadas a escala para esta demostración: no son fotografías.";

    /// <summary>Calibration of the images drawn by Scripts/generate_demo_images.py.</summary>
    private static readonly Dictionary<int, decimal> MicronsPerPixelByObjective =
        new() { [4] = 1.5m, [10] = 0.6m, [40] = 0.15m, [100] = 0.06m };

    private static readonly GroupSeed[] Collection =
    [
        new("Bacterias",
        [
            new(1, "Cianobacterias",
            [
                new("1TB01", "Gloeocapsa", "Colonias de células esféricas envueltas en vainas gelatinosas.",
                    "Vainas concéntricas visibles a 400x.", Objectives: [10, 40, 100]),
                new("1TB02", "Nostoc", "Filamentos en forma de rosario con heterocistos intercalados.",
                    Objectives: [10, 40, 100]),
                new("1TB03", "Oscillatoria", "Tricomas rectos sin vaina, con movimiento oscilatorio.",
                    "Se observa deslizamiento en preparación fresca."),
            ]),
            new(2, "Bacterias Gram",
            [
                new("2TB01", "Staphylococcus aureus", "Cocos Gram positivos agrupados en racimos.", Stain: "Gram",
                    Objectives: [40, 100]),
                new("2TB02", "Escherichia coli", "Bacilos cortos Gram negativos.", Stain: "Gram"),
            ]),
        ]),
        new("Protistas",
        [
            new(3, "Algas verdes",
            [
                new("3PR01", "Spirogyra", "Filamentos con cloroplastos en espiral.",
                    "Cloroplastos helicoidales y un núcleo en el centro de cada célula.", Objectives: [4, 10, 40]),
                new("3PR02", "Volvox", "Colonias esféricas móviles con colonias hijas en el interior.",
                    Objectives: [4, 10, 40]),
            ]),
            new(4, "Protozoos",
            [
                new("4PR01", "Paramecium", "Ciliado en forma de suela de zapato.",
                    "Vacuolas contráctiles visibles.", Objectives: [4, 10, 40]),
                new("4PR02", "Amoeba proteus", "Ameba de gran tamaño con pseudópodos lobulados."),
                new("4PR03", "Euglena", "Flagelado con estigma rojo y cloroplastos."),
            ]),
        ]),
        new("Hongos",
        [
            new(5, "Mohos",
            [
                new("5HG01", "Rhizopus", "Esporangios negros sobre esporangióforos con rizoides.",
                    Stain: "Azul de lactofenol"),
                new("5HG02", "Penicillium", "Conidióforos ramificados en forma de pincel.",
                    Stain: "Azul de lactofenol"),
            ]),
        ]),
        new("Tejidos vegetales",
        [
            new(6, "Cortes histológicos",
            [
                new("6TV01", "Tallo de monocotiledónea", "Corte transversal con haces vasculares dispersos.",
                    Stain: "Safranina y verde rápido"),
                new("6TV02", "Hoja de dicotiledónea", "Corte transversal con mesófilo en empalizada y esponjoso.",
                    "Estomas en la epidermis inferior.", "Safranina y verde rápido", Published: false),
            ]),
        ]),
    ];

    /// <summary>
    /// Seeds the sample collection if the database has no groups yet. With a storage it also adds the
    /// sample images, which the image worker then processes like any upload.
    /// </summary>
    /// <returns>True if data was inserted.</returns>
    public static async Task<bool> SeedAsync(AppDbContext db, IFileStorageService? storage = null, CancellationToken ct = default)
    {
        if (await db.Groups.AnyAsync(ct)) return false;

        foreach (var groupSeed in Collection)
        {
            var group = new Group(GroupName.Create(groupSeed.Name));
            db.Groups.Add(group);
            await db.SaveChangesAsync(ct);

            foreach (var boxSeed in groupSeed.Boxes)
            {
                var box = new Box(BoxNumber.Create(boxSeed.Number), BoxName.Create(boxSeed.Name), group.Id);
                db.Boxes.Add(box);
                await db.SaveChangesAsync(ct);

                foreach (var s in boxSeed.Slides)
                {
                    var observations = s.Objectives is null ? s.Observations : $"{s.Observations} {SyntheticNotice}".Trim();
                    var slide = new Slide(
                        SlideCode.Create(s.Code),
                        SlideName.Create(s.Name),
                        box.Id,
                        Text.Create(s.Description),
                        observations is null ? null : Text.Create(observations))
                    {
                        Stain = s.Stain is null ? null : Stain.Create(s.Stain),
                        IsPublished = s.Published,
                    };
                    db.Slides.Add(slide);
                    if (storage is not null) await AddImagesAsync(slide, s, storage);
                }
                await db.SaveChangesAsync(ct);
            }
        }
        return true;
    }

    /// <summary>Saves again the sample images whose file is gone, and queues them. Returns how many there were.</summary>
    public static async Task<int> RestoreLostImagesAsync(AppDbContext db, IFileStorageService storage, CancellationToken ct = default)
    {
        var restored = 0;
        foreach (var image in await db.Images.AsNoTracking().ToListAsync(ct))
        {
            await using var file = OpenSample(image.FileName.Value);
            if (file is null) continue;
            await using (var stored = await storage.OpenAsync(image.FileUrl.Value, cancellationToken: ct))
                if (stored is not null) continue;

            var fileUrl = ImageUrl.Create(await storage.SaveAsync(file, image.FileName.Value));
            await db.Images.Where(i => i.Id == image.Id).ExecuteUpdateAsync(s => s
                .SetProperty(i => i.FileUrl, fileUrl)
                .SetProperty(i => i.Status, ImageStatus.Processing)
                .SetProperty(i => i.ProcessingError, (ImageProcessingError?)null)
                .SetProperty(i => i.ProcessingAttempts, 0), ct);
            restored++;
        }
        return restored;
    }

    private static async Task AddImagesAsync(Slide slide, SlideSeed seed, IFileStorageService storage)
    {
        var annotations = LoadAnnotations();
        foreach (var (objective, index) in (seed.Objectives ?? []).Select((o, i) => (o, i)))
        {
            var fileName = $"{seed.Code}_{objective}x.jpg";
            await using var file = OpenSample(fileName)
                ?? throw new InvalidOperationException($"Demo image {fileName} is not embedded in the assembly.");
            var fileUrl = await storage.SaveAsync(file, fileName);
            // The slide is not saved yet: EF Core sets the foreign key through the collection.
            var image = new Image(ImageUrl.Create(fileUrl), ImageFileName.Create(fileName), ImageOrder.Create(index + 1), 0)
            {
                Objective = Objective.Create(objective),
                MicronsPerPixel = MicronsPerPixel.Create(MicronsPerPixelByObjective[objective]),
            };
            foreach (var (a, position) in annotations.GetValueOrDefault(fileName, []).Select((a, i) => (a, i + 1)))
                image.Annotations.Add(new Annotation(0, position, AnnotationLabel.Create(a.Label),
                    a.Description is null ? null : Text.Create(a.Description), AnnotationArea.Create(a.X, a.Y, a.Radius)));
            slide.Images.Add(image);
        }
    }

    /// <summary>Where the structures of each sample image are, by file name. Written by the script that draws them.</summary>
    private static Dictionary<string, AnnotationSeed[]> LoadAnnotations()
    {
        using var file = OpenSample("annotations.json")
            ?? throw new InvalidOperationException("The demo annotations are not embedded in the assembly.");
        return JsonSerializer.Deserialize<Dictionary<string, AnnotationSeed[]>>(file, JsonSerializerOptions.Web)!;
    }

    private static Stream? OpenSample(string fileName) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream("DemoImages/" + fileName);
}
