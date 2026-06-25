using GatherUp.BL;
using GatherUp.Core.DO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GatherUp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PersonController : ControllerBase
    {
        private readonly PersonService _personService;

        public PersonController(PersonService personService) => _personService = personService;

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET api/person — כל המנהלים
        [HttpGet]
        public IActionResult GetAll() => Ok(_personService.GetAllManagers());

        // GET api/person/{id}
        [HttpGet("{id}")]
        public IActionResult GetById(int id) => Ok(_personService.GetManagerById(id));

        // GET api/person/me
        [HttpGet("me")]
        public IActionResult GetMe() => Ok(_personService.GetManagerById(CurrentUserId));

        // PUT api/person/{id} — עריכה עצמית בלבד
        [HttpPut("{id}")]
        public IActionResult Update(int id, [FromBody] EventManager manager)
        {
            if (id != CurrentUserId)
                return Forbid();
            manager.Id = id;
            _personService.UpdateManager(manager);
            return NoContent();
        }
    }
}
