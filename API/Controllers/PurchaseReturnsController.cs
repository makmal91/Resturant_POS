using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.Application.Returns;
using POSSystem.Domain;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/purchase-returns")]
public class PurchaseReturnsController : ReturnsControllerBase
{
    public PurchaseReturnsController(IReturnService returns) : base(returns) { }

    protected override ReturnType Type => ReturnType.Purchase;
}
