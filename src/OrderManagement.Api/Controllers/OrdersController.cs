using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Documents.GetOrderDocuments;
using OrderManagement.Application.Orders.GetAllOrders;

namespace OrderManagement.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly GetAllOrdersQueryHandler _getAllOrdersHandler;
    private readonly GetOrderDocumentsQueryHandler _getDocumentsHandler;

    public OrdersController(
        GetAllOrdersQueryHandler getAllOrdersHandler,
        GetOrderDocumentsQueryHandler getDocumentsHandler)
    {
        _getAllOrdersHandler = getAllOrdersHandler;
        _getDocumentsHandler = getDocumentsHandler;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllOrders(CancellationToken cancellationToken)
    {
        var orders = await _getAllOrdersHandler.HandleAsync(cancellationToken);
        return Ok(orders);
    }

    [HttpGet("{orderNumber}/documents")]
    public async Task<IActionResult> GetDocuments(string orderNumber, CancellationToken cancellationToken)
    {
        var documents = await _getDocumentsHandler.HandleAsync(orderNumber, cancellationToken);
        return Ok(documents);
    }
}
