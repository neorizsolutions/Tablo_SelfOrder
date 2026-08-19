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
    [AllowAnonymous]
    [Route("api/v{version:apiVersion}/public/orders")]
    public class PublicOrdersController : ApiControllerBase
    {
        private readonly IOrderService _orderService;

        public PublicOrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<PublicOrderResponse>>> CreatePublicOrder([FromBody] CreatePublicOrderRequest request)
        {
            var response = await _orderService.CreatePublicOrderAsync(request);
            return Ok(ApiResponse<PublicOrderResponse>.Success(response, "Order placed successfully."));
        }

        [HttpGet("{publicOrderToken}")]
        public async Task<ActionResult<ApiResponse<PublicOrderResponse>>> GetPublicOrder(string publicOrderToken)
        {
            var response = await _orderService.GetPublicOrderAsync(publicOrderToken);
            return Ok(ApiResponse<PublicOrderResponse>.Success(response, "Order retrieved successfully."));
        }
    }
}
