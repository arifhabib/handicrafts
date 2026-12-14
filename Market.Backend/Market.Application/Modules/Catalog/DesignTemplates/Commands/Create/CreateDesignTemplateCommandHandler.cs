namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Create;

public sealed class CreateDesignTemplateCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreateDesignTemplateCommand,int>
{
    public async Task<int> Handle(CreateDesignTemplateCommand request, CancellationToken ct)
    {
        {
            bool typeExists = await ctx.PersonalizationTypes
                .AnyAsync(x => x.Id == request.PersonalizationTypeId, ct);

            if (!typeExists)
                throw new MarketNotFoundException($"Vrsta personalizacije (ID={request.PersonalizationTypeId}) nije pronađena.");

            var name = request.Name.Trim();
            bool nameTaken = await ctx.DesignTemplates
                .AnyAsync(x => x.PersonalizationTypeId == request.PersonalizationTypeId 
                && x.Name.ToLower()==name.ToLower(), ct);

            if (nameTaken)
                throw new MarketConflictException($"Motiv sa nazivom {name} već postoji za ovu vrstu personalizacije.");

            var entity = new DesignTemplateEntity
            {
                Name = name,
                ImageUrl = request.ImageUrl.Trim(),
                PersonalizationTypeId = request.PersonalizationTypeId,
                IsEnabled = request.IsEnabled
            };

            ctx.DesignTemplates.Add(entity);
            await ctx.SaveChangesAsync(ct);

            return entity.Id;


        }
    }
}
