using Market.Application.Modules.Sales.Orders.Commands.Confirm;
using Market.Application.Modules.Sales.Orders.Commands.Create;
using Market.Application.Modules.Sales.Orders.Commands.Status;
using Market.Application.Modules.Sales.Orders.Commands.Update;
using Market.Application.Modules.Sales.Orders.Queries.GetById;
using Market.Application.Modules.Sales.Orders.Queries.List;
using Market.Application.Modules.Sales.Orders.Queries.ListWithItems;
using Market.Domain.Entities.Sales;
using Market.Shared.Constants;
using Market.Application.Modules.Sales.Orders.Commands.Reject;
using Market.Application.Modules.Sales.Orders.Commands.Cancel;

namespace Market.API.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<int>> Create(CreateOrderCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);

        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    public async Task Update(int id, UpdateOrderCommand command, CancellationToken ct)
    {
        // ID from the route takes precedence
        command.Id = id;
        await sender.Send(command, ct);
        // no return -> 204 No Content
    }

    [HttpGet("{id:int}")]
    public async Task<GetOrderByIdQueryDto> GetById(int id, CancellationToken ct)
    {
        var dto = await sender.Send(new GetOrderByIdQuery { Id = id }, ct);
        return dto; // if NotFoundException -> 404 via middleware
    }
    [HttpGet]
    public async Task<PageResult<ListOrdersQueryDto>> List([FromQuery] ListOrdersQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    [HttpGet("with-items")]
    public async Task<PageResult<ListOrdersWithItemsQueryDto>> ListWithItems([FromQuery] ListOrdersWithItemsQuery query, CancellationToken ct)
    {
        var result = await sender.Send(query, ct);
        return result;
    }

    [HttpPut("{id:int}/change-status")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task ChangeStatus(int id, [FromBody] ChangeOrderStatusCommand command, CancellationToken ct)
    {
        command.Id = id;
        await sender.Send(command, ct);
        // no return -> 204 No Content
    }
    [HttpPut("{id:int}/confirm")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Confirm(int id, ConfirmOrderCommand command, CancellationToken ct)
    {
        command.Id = id;
        await sender.Send(command, ct);
    }
    [HttpPut("{id:int}/reject")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Reject(int id, RejectOrderCommand command, CancellationToken ct)
    {
        command.Id = id;
        await sender.Send(command, ct);
    }

    // bez Admin politike: otkazuje kupac (handler pazi da je narudžba njegova)
    [HttpPut("{id:int}/cancel")]
    public async Task Cancel(int id, CancellationToken ct)
    {
        await sender.Send(new CancelMyOrderCommand { Id = id }, ct);
    }

}