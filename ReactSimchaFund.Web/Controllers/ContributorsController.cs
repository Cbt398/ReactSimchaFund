using Microsoft.AspNetCore.Mvc;
using ReactSimchaFund.Data;

namespace ReactSimchaFund.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContributorsController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public ContributorsController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var repository = new ContributorsRepository(GetConnectionString());
        return Ok(repository.GetContributors());
    }

    [HttpGet("{id}")]
    public IActionResult Get(int id)
    {
        var repository = new ContributorsRepository(GetConnectionString());
        var contributor = repository.GetContributorDetails(id);
        if (contributor == null)
        {
            return NotFound();
        }

        return Ok(contributor);
    }

    [HttpPost]
    public IActionResult Post(AddContributorRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest("Name is required.");
        }

        var repository = new ContributorsRepository(GetConnectionString());
        repository.AddContributor(request.Name, request.PhoneNumber, request.Notes, request.OpeningDeposit);

        return Ok();
    }

    [HttpPost("{id}/deposits")]
    public IActionResult Deposit(int id, AddDepositRequest request)
    {
        if (request.Amount <= 0)
        {
            return BadRequest("Deposit amount must be greater than zero.");
        }

        var repository = new ContributorsRepository(GetConnectionString());
        repository.AddDeposit(id, request.Amount, request.Description);

        return Ok();
    }

    private string GetConnectionString()
    {
        return _configuration.GetConnectionString("ConStr");
    }
}

public class AddContributorRequest
{
    public string Name { get; set; }
    public string PhoneNumber { get; set; }
    public string Notes { get; set; }
    public decimal OpeningDeposit { get; set; }
}

public class AddDepositRequest
{
    public decimal Amount { get; set; }
    public string Description { get; set; }
}
