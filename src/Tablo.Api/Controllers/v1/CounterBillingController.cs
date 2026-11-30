using System;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tablo.Api.Common;
using Tablo.Api.Filters;
using Tablo.Application.CounterBilling;
using Tablo.Domain.Common;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [Authorize]
    [RequireActiveRestaurant]
    [Route("api/v{version:apiVersion}/counter/billing")]
    public class CounterBillingController : ApiControllerBase
    {
        private readonly ICounterBillingService _counterBillingService;

        public CounterBillingController(ICounterBillingService counterBillingService)
        {
            _counterBillingService = counterBillingService;
        }

        [HttpGet("menu")]
        [RequireRestaurantModule(AppModules.CounterBilling)]
        [RequirePermission("order.create")]
        public async Task<ActionResult<ApiResponse<CounterMenuResponse>>> GetMenu()
        {
            var response = await _counterBillingService.GetCounterMenuAsync();
            return Ok(ApiResponse<CounterMenuResponse>.Success(response, "Counter menu retrieved successfully."));
        }

        [HttpPost("submit")]
        [RequireRestaurantModule(AppModules.CounterBilling)]
        [RequirePermission("order.create")]
        public async Task<ActionResult<ApiResponse<CounterBillResponse>>> SubmitBill([FromBody] SubmitCounterBillRequest request)
        {
            var response = await _counterBillingService.SubmitCounterBillAsync(request);
            return Ok(ApiResponse<CounterBillResponse>.Success(response, "Counter bill completed successfully."));
        }

        [HttpGet("bills/unpaid")]
        [RequireRestaurantModule(AppModules.CounterBilling)]
        [RequirePermission("order.create")]
        public async Task<ActionResult<ApiResponse<System.Collections.Generic.List<CounterBillResponse>>>> GetUnpaidBills()
        {
            var response = await _counterBillingService.GetUnpaidBillsAsync();
            return Ok(ApiResponse<System.Collections.Generic.List<CounterBillResponse>>.Success(response));
        }

        [HttpPost("bills/{id:guid}/payments")]
        [RequireRestaurantModule(AppModules.CounterBilling)]
        [RequirePermission("order.create")]
        public async Task<ActionResult<ApiResponse<CounterBillResponse>>> CollectPayment(Guid id, [FromBody] CollectCounterPaymentRequest request)
        {
            var response = await _counterBillingService.CollectPaymentAsync(id, request);
            return Ok(ApiResponse<CounterBillResponse>.Success(response, "Bill marked paid."));
        }

        [HttpGet("bills/{id:guid}")]
        [RequirePermission("order.view")]
        public async Task<ActionResult<ApiResponse<CounterBillResponse>>> GetBillById(Guid id)
        {
            var response = await _counterBillingService.GetBillByIdAsync(id);
            return Ok(ApiResponse<CounterBillResponse>.Success(response, "Bill retrieved successfully."));
        }

        [HttpGet("bills/by-number/{orderNumber}")]
        [RequirePermission("order.view")]
        public async Task<ActionResult<ApiResponse<CounterBillResponse>>> GetBillByOrderNumber(string orderNumber)
        {
            var response = await _counterBillingService.GetBillByOrderNumberAsync(orderNumber);
            return Ok(ApiResponse<CounterBillResponse>.Success(response, "Bill retrieved successfully."));
        }
    }
}

