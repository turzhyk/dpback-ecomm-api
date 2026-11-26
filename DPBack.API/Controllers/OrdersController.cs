using System.Security.Claims;
using DPBack.Application.Contracts;
using DPBack.Application.Abstractions;
using DPBack.Application.Contracts.Order.Response;
using DPBack.Domain.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DPBack.API.Controllers
{
    [ApiController]
    [Route("orders")]
    public class OrdersController(
        IOrdersService service,
        IReceiptService receiptService
    ) : ControllerBase
    {
        private Guid? GetCurrentUserId()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return null;
            return Guid.Parse(userId);
        }

        private UserRole? GetCurrentUserRole()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (Enum.TryParse<UserRole>(role, ignoreCase: true, out var userRole))
            {
                return userRole;
            }

            return null;
        }

        [HttpGet]
        [Authorize]
        public async Task<ActionResult<List<OrderResponse>>> GetOrdersFiltered(
            [FromQuery] OrdersFilteredRequestDto request, CancellationToken cToken)
        {
            var response = await service.GetFilteredAsync(request, cToken);
            return Ok(response);
        }

        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<OrderResponse>> GetOrderById(Guid id, CancellationToken cToken)
        {
            var userId = GetCurrentUserId();
            if (userId is not Guid user)
                throw new UnauthorizedAccessException();

            var result = await service.GetByIdAsync(user, id, cToken);
            return Ok(result);
        }

        [HttpPatch("{id}/assigned")]
        [Authorize(Roles = "Admin, Worker")]
        public async Task<ActionResult> AssignOrderToWorker(Guid id, [FromBody] AssignOrderRequest request,
            CancellationToken cToken)
        {
            await service.AssignToOperatorAsync(id, request.AuthorLogin, cToken);
            return Ok();
        }

        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Admin, Worker")]
        public async Task<ActionResult> ChangeOrderStatus(Guid id, [FromBody] ChangeOrderStatusRequest request,
            CancellationToken cToken)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
                throw new UnauthorizedAccessException();
            await service.ChangeStatusAsync(id, userId.ToString()!, request.Status, cToken);
            return Ok();
        }

        [HttpPost("/drafts")]
        public async Task<ActionResult<Guid>> CreateOrderDraft([FromBody] CreateOrderDraftRequest request,
            CancellationToken cToken)
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();
            if (userId is null || userRole is null)
                return Unauthorized();
            var result = await service.CreateDraftAsync(userId.Value, userRole.Value, request, cToken);
            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<CreateOrderResponse>> CreateOrder([FromBody] CreateOrderRequest request,
            CancellationToken cToken)
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();
            if (userId is null)
                return Unauthorized();
            // var userId = GetCurrentUserId();
            var response = await service.CreateAsync(userId.GetValueOrDefault(), userRole.GetValueOrDefault(), request,
                cToken);
            return Ok(response);
        }

        [HttpGet("{id}/paymentStatus")]
        public async Task<ActionResult<GetOrderPaymentStatusResponse>> GetOrderPaymentStatus(Guid id,
            CancellationToken cToken)
        {
            // var userId = GetCurrentUserId();
            // var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var status = await service.GetPaymentStatusAsync(id, cToken);
            var response = new GetOrderPaymentStatusResponse(status);
            return Ok(response);
        }

        [HttpPost("{id}/suspend")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> SuspendOrder(Guid id, CancellationToken cToken)
        {
            await service.SuspendOrderAsync(id, cToken);
            return Ok();
        }

        [HttpGet("{id}/receipt")]
        public async Task<IActionResult> GetReceipt([FromRoute] Guid id, CancellationToken cToken)
        {
            var result = await receiptService.GetReceiptFileAsync(id, cToken);
            var fileName = $"receipt_for_{id}.pdf";
            return File(result.pdf, "application/pdf", fileName);
        }

        [HttpGet("{id}/payment")]
        public Task<string?> GetPaymentLink(Guid id, CancellationToken cToken)
        {
            throw new NotImplementedException();
        }
    }
}