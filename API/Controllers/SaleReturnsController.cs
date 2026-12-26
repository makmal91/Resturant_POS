using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSSystem.Application.Returns;
using POSSystem.Domain;

namespace POSSystem.API.Controllers;

[Authorize]
[ApiController]
[Route("api/sale-returns")]
public class SaleReturnsController : ReturnsControllerBase
{
    public SaleReturnsController(IReturnService returns) : base(returns) { }

    protected override ReturnType Type => ReturnType.Sale;
}
