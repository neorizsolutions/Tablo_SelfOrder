using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tablu.Api.Common;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Orders;

namespace Tablu.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [Authorize]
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
        public async Task<ActionResult<ApiResponse<IEnumerable<OrderResponse>>>> GetOrders()
        {
            var response = await _orderService.GetOrdersAsync();
            return Ok(ApiResponse<IEnumerable<OrderResponse>>.Success(response, "Orders retrieved successfully."));
        }

        [HttpGet("{id:guid}")]
        [RequirePermission("order.view")]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> GetOrder(Guid id)
        {
            var response = await _orderService.GetOrderByIdAsync(id);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Order retrieved successfully."));
        }

        [HttpPost("{id:guid}/accept")]
        [RequirePermission("order.accept")]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> AcceptOrder(Guid id)
        {
            var response = await _orderService.AcceptOrderAsync(id);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Order accepted successfully."));
        }

        [HttpPost("{id:guid}/prepare")]
        [RequirePermission("order.prepare")]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> PrepareOrder(Guid id)
        {
            var response = await _orderService.PrepareOrderAsync(id);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Order is now being prepared."));
        }

        [HttpPost("{id:guid}/ready")]
        [RequirePermission("order.ready")]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> ReadyOrder(Guid id)
        {
            var response = await _orderService.ReadyOrderAsync(id);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Order marked as ready."));
        }

        [HttpPost("{id:guid}/serve")]
        [RequirePermission("order.serve")]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> ServeOrder(Guid id)
        {
            var response = await _orderService.ServeOrderAsync(id);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Order marked as served."));
        }

        [HttpPost("{id:guid}/cancel")]
        [RequirePermission("order.serve")]
        public async Task<ActionResult<ApiResponse<OrderResponse>>> CancelOrder(Guid id)
        {
            var response = await _orderService.CancelOrderAsync(id);
            return Ok(ApiResponse<OrderResponse>.Success(response, "Order cancelled successfully."));
        }
    }
}
