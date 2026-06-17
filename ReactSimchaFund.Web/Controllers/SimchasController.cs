using Microsoft.AspNetCore.Mvc;
using ReactSimchaFund.Data;

namespace ReactSimchaFund.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SimchasController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public SimchasController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var repository = new SimchasRepository(GetConnectionString());
        return Ok(repository.GetSimchas());
    }

    [HttpPost]
    public IActionResult Post(AddSimchaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest("Name is required.");
        }

        var repository = new SimchasRepository(GetConnectionString());
        repository.AddSimcha(request.Name, request.SimchaDate, request.GiftDescription, request.TotalGiftCost);

        return Ok();
    }

    [HttpGet("{id}/contributions")]
    public IActionResult Contributions(int id)
    {
        var repository = new SimchasRepository(GetConnectionString());
        var setup = repository.GetContributionSetup(id);
        if (setup == null)
        {
            return NotFound();
        }

        return Ok(setup);
    }

    [HttpPost("{id}/contributions")]
    public IActionResult SaveContributions(int id, SaveContributionsRequest request)
    {
        var repository = new SimchasRepository(GetConnectionString());
        var error = repository.SaveContributions(id, request.Contributions ?? new List<ContributionInput>());
        if (error != null)
        {
            return BadRequest(error);
        }

        return Ok();
    }

    private string GetConnectionString()
    {
        return _configuration.GetConnectionString("ConStr");
    }
}

public class AddSimchaRequest
{
    public string Name { get; set; }
    public DateTime SimchaDate { get; set; }
    public string GiftDescription { get; set; }
    public decimal TotalGiftCost { get; set; }
}

public class SaveContributionsRequest
{
    public List<ContributionInput> Contributions { get; set; }
}
