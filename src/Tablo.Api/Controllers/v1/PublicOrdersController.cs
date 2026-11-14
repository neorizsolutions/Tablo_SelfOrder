using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tablo.Api.Common;
using Tablo.Api.Filters;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Orders;
using Tablo.Domain.Common;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicEndpoint")]
    [RequireRestaurantModule(AppModules.OnlineOrdering)]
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

        [HttpGet("{publicOrderToken}/receipt")]
        public async Task<IActionResult> GetReceipt(string publicOrderToken, [FromServices] IReceiptService receiptService)
        {
            var orderId = await _orderService.GetOrderIdByPublicTokenAsync(publicOrderToken);
            var pdfBytes = await receiptService.GenerateReceiptPdfAsync(orderId);
            return File(pdfBytes, "application/pdf", $"Receipt_{publicOrderToken}.pdf");
        }

        [HttpPost("{publicOrderToken}/release-reservation")]
        public async Task<ActionResult<ApiResponse<object>>> ReleaseReservation(string publicOrderToken)
        {
            await _orderService.ReleasePublicReservationAsync(publicOrderToken);
            return Ok(ApiResponse<object>.Success(null, "Reservation released successfully."));
        }
    }
}
