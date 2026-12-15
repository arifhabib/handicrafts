namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Update;

public sealed class UpdateDesignTemplateCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdateDesignTemplateCommand, Unit>
{
    public async Task<Unit> Handle(UpdateDesignTemplateCommand request, CancellationToken ct)
    {
        var entity = await ctx.DesignTemplates
            .FirstOrDefaultAsync(x=> x.Id == request.Id,ct);
        if(entity is  null)
            throw new MarketNotFoundException($"Motiv (ID={request.Id}) nije pronađen");

        bool typeExists = await ctx.PersonalizationTypes
            .AnyAsync(x=>x.Id == request.PersonalizationTypeId,ct);
        if (!typeExists)
            throw new MarketNotFoundException($"Vrsta personalizavije (ID={request.PersonalizationTypeId}) nije pronađena");

        var name = request.Name.Trim();
        bool nameTaken=await ctx.DesignTemplates
            .AnyAsync(x=>x.Id!=request.Id
                        && x.PersonalizationTypeId ==request.PersonalizationTypeId
                        && x.Name.ToLower()==name.ToLower(),ct);

        if (nameTaken)
            throw new MarketConflictException($"Motiv sa nazivom {name} već postoji");

        entity.Name = name;
        entity.ImageUrl = request.ImageUrl.Trim();
        entity.PersonalizationTypeId = request.PersonalizationTypeId;
        entity.IsEnabled = request.IsEnabled;

        await ctx.SaveChangesAsync(ct);
        return Unit.Value;
    
    
    }

}
