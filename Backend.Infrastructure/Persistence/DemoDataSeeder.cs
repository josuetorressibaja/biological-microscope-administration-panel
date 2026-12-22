using Microsoft.EntityFrameworkCore;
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
        string? Stain = null, bool Published = true);

    private sealed record BoxSeed(int Number, string Name, SlideSeed[] Slides);

    private sealed record GroupSeed(string Name, BoxSeed[] Boxes);

    private static readonly GroupSeed[] Collection =
    [
        new("Bacterias",
        [
            new(1, "Cianobacterias",
            [
                new("1TB01", "Gloeocapsa", "Colonias de células esféricas envueltas en vainas gelatinosas.",
                    "Vainas concéntricas visibles a 400x."),
                new("1TB02", "Nostoc", "Filamentos en forma de rosario con heterocistos intercalados."),
                new("1TB03", "Oscillatoria", "Tricomas rectos sin vaina, con movimiento oscilatorio.",
                    "Se observa deslizamiento en preparación fresca."),
            ]),
            new(2, "Bacterias Gram",
            [
                new("2TB01", "Staphylococcus aureus", "Cocos Gram positivos agrupados en racimos.", Stain: "Gram"),
                new("2TB02", "Escherichia coli", "Bacilos cortos Gram negativos.", Stain: "Gram"),
            ]),
        ]),
        new("Protistas",
        [
            new(3, "Algas verdes",
            [
                new("3PR01", "Spirogyra", "Filamentos con cloroplastos en espiral.",
                    "Conjugación escalariforme en algunos filamentos."),
                new("3PR02", "Volvox", "Colonias esféricas móviles con colonias hijas en el interior."),
            ]),
            new(4, "Protozoos",
            [
                new("4PR01", "Paramecium", "Ciliado en forma de suela de zapato.",
                    "Vacuolas contráctiles visibles."),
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

    /// <summary>Seeds the sample collection if the database has no groups yet.</summary>
    /// <returns>True if data was inserted.</returns>
    public static async Task<bool> SeedAsync(AppDbContext db, CancellationToken ct = default)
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
                    db.Slides.Add(new Slide(
                        SlideCode.Create(s.Code),
                        SlideName.Create(s.Name),
                        box.Id,
                        Text.Create(s.Description),
                        s.Observations is null ? null : Text.Create(s.Observations))
                    {
                        Stain = s.Stain is null ? null : Stain.Create(s.Stain),
                        IsPublished = s.Published,
                    });
                }
                await db.SaveChangesAsync(ct);
            }
        }
        return true;
    }
}
