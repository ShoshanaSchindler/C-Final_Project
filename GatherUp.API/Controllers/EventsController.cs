using GatherUp.BL;
using GatherUp.Core.DO;
using GatherUp.Core.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GatherUp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EventsController : ControllerBase
    {
        private readonly EventService _eventService;

        public EventsController(EventService eventService) => _eventService = eventService;

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET api/events  - כל האירועים [AllowAnonymous]
        [AllowAnonymous]
        [HttpGet]
        public IActionResult GetAll() => Ok(_eventService.GetAll());

        // GET api/events/{id} - פרטי אירוע [AllowAnonymous]
        [AllowAnonymous]
        [HttpGet("{id}")]
        public IActionResult GetById(int id) => Ok(_eventService.GetById(id));

        // GET api/events/my - האירועים שלי כמנהל
        [HttpGet("my")]
        public IActionResult GetMyEvents() => Ok(_eventService.GetByManager(CurrentUserId));

        // GET api/events/participating - האירועים שלי כמשתתף
        [HttpGet("participating")]
        public IActionResult GetParticipatingEvents() => Ok(_eventService.GetByParticipant(CurrentUserId));

        // POST api/events - יצירת אירוע חדש
        [HttpPost]
        public IActionResult Create([FromBody] Event ev)
        {
            ev.EventManagerId = CurrentUserId;
            var created = _eventService.CreateEvent(ev);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // PUT api/events/{id} - עדכון אירוע (רק מנהל האירוע)
        [HttpPut("{id}")]
        public IActionResult Update(int id, [FromBody] Event ev)
        {
            ev.Id = id;
            _eventService.UpdateEvent(CurrentUserId, ev);
            return NoContent();
        }
    }
}
