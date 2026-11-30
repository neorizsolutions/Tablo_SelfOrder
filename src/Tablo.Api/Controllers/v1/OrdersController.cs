using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tablo.Api.Common;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Models;
using Tablo.Application.Orders;
using Tablo.Api.Filters;
using Tablo.Domain.Common;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [Authorize]
    [RequireActiveRestaurant]
    [RequireRestaurantModule(AppModules.OnlineOrdering)]
    [Route("api/v{version:apiVersion}/orders")]
    public class OrdersController : ApiControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpPost]
        // Authorize staff user context to verify tenant context securely
        public async Task<ActionResult<ApiResponse<OrderResponse>>> CreateOrder([FromBody] CreateOrderRequest request)
        {
            var response = await _orderService.CreateOrderAsync(request);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Order created successfully."));
        }

        [HttpGet]
        [RequirePermission("order.view")]
        public async Task<ActionResult<ApiResponse<PagedResponse<OrderResponse>>>> GetOrders([FromQuery] PagedRequest request, [FromQuery] DateOnly? date, [FromQuery] DateTimeOffset? startUtc, [FromQuery] DateTimeOffset? endUtc)
        {
            var response = await _orderService.GetOrdersAsync(request, date: date, startUtc: startUtc, endUtc: endUtc);
            return Ok(ApiResponse<PagedResponse<OrderResponse>>.Success(response, "Orders retrieved successfully."));
        }

        [HttpGet("{id:guid}")]
        [RequirePermission("order.view")]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> GetOrder(Guid id)
        {
            var response = await _orderService.GetOrderByIdAsync(id);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Order retrieved successfully."));
        }

        [HttpPost("{id:guid}/cancel")]
        [RequirePermission("order.serve")]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> CancelOrder(Guid id)
        {
            var response = await _orderService.CancelOrderAsync(id);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Order cancelled successfully."));
        }

        [HttpGet("barcode/{publicOrderToken}")]
        [Authorize]
        [RequireRestaurantModule(AppModules.CollectionScanner)]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> GetOrderByBarcode(string publicOrderToken)
        {
            var response = await _orderService.GetOrderByPublicTokenForScannerAsync(publicOrderToken);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Paid order retrieved successfully."));
        }

        [HttpPost("barcode/{publicOrderToken}/process")]
        [Authorize]
        [RequireRestaurantModule(AppModules.CollectionScanner)]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> ProcessOrderByBarcode([FromRoute] string publicOrderToken)
        {
            var response = await _orderService.ProcessBillByPublicTokenAsync(publicOrderToken);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Bill processed successfully."));
        }
    }
}
