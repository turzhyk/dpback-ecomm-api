using System.Security.Claims;
using DPBack.Application.Abstractions;
using DPBack.Application.Contracts;
using DPBack.Application.Contracts.Customers;
using DPBack.Application.Contracts.User.Response;
using DPBack.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DPBack.API.Controllers;

[Route("customers")]
[ApiController]
public class CustomerController(IOrdersService ordersService) : ControllerBase
{
    private (Guid id, UserRole role) GetUser()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId is null)
            throw new UnauthorizedAccessException();
        var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
        return (Guid.Parse(userId), Enum.Parse<UserRole>(userRole));
    }
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<CustomerResponseDto>> Create([FromBody] CustomerCreateRequest request,
        CancellationToken cToken)
    {
        var result = await ordersService.CreateCustomerAsync(request, cToken);
        return Ok(result);
    }

    [Authorize]
    [HttpGet]
    public Task<ActionResult<CustomersResponseDto>> GetAll(CancellationToken cToken)
    {
        throw new NotImplementedException();
    }

    [Authorize]
    [HttpGet("by-phone")]
    public async Task<ActionResult<CustomerResponseDto?>> GetByPhone(string phone, CancellationToken cToken)
    {
        var result = await ordersService.GetCustomerByPhoneAsync(phone, cToken);
        return new JsonResult(result);
    }

    [Authorize]
    [HttpGet("{id}/addresses")]
    public async Task<ActionResult<List<CustomerAddressResponse>>> GetCustomerAddresses(Guid id,
        CancellationToken cToken)
    {
        // var CustomerId = GetCurrentCustomerId();
        var result = await ordersService.GetAddressesByCustomerIdAsync(id, cToken);
        return Ok(result);
    }

    [Authorize]
    [HttpPost("addresses")]
    public async Task<ActionResult> AddCustomerAddress([FromBody] CustomerAddressCreateRequest request,
        CancellationToken cToken)
    {
        var (userId, userRole) = GetUser();
        await ordersService.AddCustomerAddressAsync(userId, userRole, request, cToken);
        return Ok();
    }

    [HttpPatch("addresses/{addressId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> ChangeCustomerAddress(Guid addressId,
        [FromBody] CustomerAddressModifyRequest request, CancellationToken cToken)
    {
        var (userId, userRole) = GetUser();
       
        await ordersService.ModifyCustomerAddressAsync(userId, userRole, addressId, request, cToken);
        return Ok();
    }

    [HttpDelete("addresses")]
    [Authorize]
    public async Task<ActionResult> DeleteCustomerAddress([FromBody] CustomerAddressDeleteRequest request,
        CancellationToken cToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId is null)
            return Unauthorized();
        await ordersService.DeleteCustomerAddress(Guid.Parse(userId), request, cToken);
        return Ok();
    }
}