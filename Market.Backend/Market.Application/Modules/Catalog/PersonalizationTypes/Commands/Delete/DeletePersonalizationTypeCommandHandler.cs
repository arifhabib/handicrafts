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

        // Soft delete (DatabaseContext sets IsDeleted instead of deleting the row).
        // When products and orders start using personalization types (#9, #11),
        // a type that is still in use will be blocked here, as a category with products is.
        ctx.PersonalizationTypes.Remove(entity);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
