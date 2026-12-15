namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Delete;

public sealed class DeleteDesignTemplateCommandHandler (IAppDbContext ctx)
    : IRequestHandler<DeleteDesignTemplateCommand,Unit>
{
    public async Task<Unit> Handle(DeleteDesignTemplateCommand request,CancellationToken ct)
    {
        var entity= await ctx.DesignTemplates
            .FirstOrDefaultAsync(x=> x.Id == request.Id,ct);

        if (entity is null)
            throw new MarketNotFoundException($"Motiv (ID={request.Id}) nije pronađen.");

        ctx.DesignTemplates .Remove(entity);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;

    }
}

