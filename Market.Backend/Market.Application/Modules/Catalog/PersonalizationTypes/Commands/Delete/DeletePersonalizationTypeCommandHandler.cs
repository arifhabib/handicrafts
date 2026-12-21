namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Delete;

public sealed class DeletePersonalizationTypeCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<DeletePersonalizationTypeCommand, Unit>
{
    public async Task<Unit> Handle(DeletePersonalizationTypeCommand request, CancellationToken ct)
    {
        // Defense in depth: the endpoint is already protected by the "Admin" policy.
        if (!currentUser.IsAdmin)
            throw new MarketForbiddenException("Samo administrator može brisati vrste personalizacije.");

        var entity = await ctx.PersonalizationTypes
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (entity is null)
            throw new MarketNotFoundException($"Vrsta personalizacije (ID={request.Id}) nije pronađena.");

        // A type that products or design templates still use cannot be deleted (409), as a category with products.
        // Soft delete is an UPDATE and never reaches the database's Restrict rule, so it is checked here.
        if (await ctx.Products.AnyAsync(x => x.PersonalizationTypeId == request.Id, ct))
            throw new MarketConflictException($"Vrstu personalizacije {entity.Name} koriste proizvodi. Prvo im promijenite vrstu personalizacije.");

        if (await ctx.DesignTemplates.AnyAsync(x => x.PersonalizationTypeId == request.Id, ct))
            throw new MarketConflictException($"Vrsta personalizacije {entity.Name} ima gotove motive. Prvo obrišite motive.");

        // Soft delete (DatabaseContext sets IsDeleted instead of deleting the row).
        ctx.PersonalizationTypes.Remove(entity);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
