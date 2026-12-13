namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Update;

public sealed class UpdatePersonalizationTypeCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdatePersonalizationTypeCommand, Unit>
{
    public async Task<Unit> Handle(UpdatePersonalizationTypeCommand request, CancellationToken ct)
    {
        var entity = await ctx.PersonalizationTypes
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (entity is null)
            throw new MarketNotFoundException($"Vrsta personalizacije (ID={request.Id}) nije pronađena.");

        var name = request.Name.Trim();

        // Same name is allowed for the same record (renaming to itself), not for another one.
        bool exists = await ctx.PersonalizationTypes
            .AnyAsync(x => x.Id != request.Id && x.Name.ToLower() == name.ToLower(), ct);
        if (exists)
            throw new MarketConflictException($"Vrsta personalizacije sa nazivom {name} već postoji.");

        entity.Name = name;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.PriceKm = request.PriceKm;
        entity.ProductionDays = request.ProductionDays;
        entity.AllowsText = request.AllowsText;
        entity.AllowsImage = request.AllowsImage;
        entity.MaxTextLength = request.AllowsText ? request.MaxTextLength : null;
        entity.MinImageWidthPx = request.AllowsImage ? request.MinImageWidthPx : null;
        entity.IsEnabled = request.IsEnabled;

        await ctx.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
