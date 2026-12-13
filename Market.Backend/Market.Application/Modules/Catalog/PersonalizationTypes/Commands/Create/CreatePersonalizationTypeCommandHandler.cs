namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Create;

public sealed class CreatePersonalizationTypeCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreatePersonalizationTypeCommand, int>
{
    public async Task<int> Handle(CreatePersonalizationTypeCommand request, CancellationToken ct)
    {
        // Input format is checked by CreatePersonalizationTypeCommandValidator (400).
        // The unique name needs the database, so it is checked here (409).
        var name = request.Name.Trim();

        bool exists = await ctx.PersonalizationTypes
            .AnyAsync(x => x.Name.ToLower() == name.ToLower(), ct);
        if (exists)
            throw new MarketConflictException($"Vrsta personalizacije sa nazivom {name} već postoji.");

        var entity = new PersonalizationTypeEntity
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            PriceKm = request.PriceKm,
            ProductionDays = request.ProductionDays,
            AllowsText = request.AllowsText,
            AllowsImage = request.AllowsImage,
            // A limit is stored only for what is allowed, so the data never contradicts itself.
            MaxTextLength = request.AllowsText ? request.MaxTextLength : null,
            MinImageWidthPx = request.AllowsImage ? request.MinImageWidthPx : null,
            IsEnabled = request.IsEnabled
        };

        ctx.PersonalizationTypes.Add(entity);
        await ctx.SaveChangesAsync(ct);

        return entity.Id;
    }
}
