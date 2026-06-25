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
    public class ParticipantsController : ControllerBase
    {
        private readonly ParticipantService _participantService;
        private readonly EventService _eventService;

        public ParticipantsController(ParticipantService participantService, EventService eventService)
        {
            _participantService = participantService;
            _eventService       = eventService;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET api/participants/event/{eventId}
        [HttpGet("event/{eventId}")]
        public IActionResult GetByEvent(int eventId) =>
            Ok(_participantService.GetEventParticipants(eventId));

        // GET api/participants/{id}
        [HttpGet("{id}")]
        public IActionResult GetById(int id) =>
            Ok(_participantService.GetById(id));

        // POST api/participants/event/{eventId} — רק מנהל האירוע
        [HttpPost("event/{eventId}")]
        public IActionResult AddToEvent(int eventId, [FromBody] Participant participant)
        {
            if (!_eventService.IsManager(eventId, CurrentUserId))
                return Forbid();
            _participantService.AddParticipantToEvent(eventId, participant);
            return CreatedAtAction(nameof(GetById), new { id = participant.Id }, participant);
        }

        // PUT api/participants/{id}/attendance
        [HttpPut("{id}/attendance")]
        public IActionResult ConfirmAttendance(int id, [FromBody] AttendanceRequest req)
        {
            _participantService.ConfirmAttendance(id, req.IsAttending);
            return NoContent();
        }

        // PUT api/participants/{id} — עדכון פרטי משתתף (רק מנהל)
        [HttpPut("{id}")]
        public IActionResult Update(int id, [FromBody] Participant participant)
        {
            participant.Id = id;
            _participantService.Update(participant);
            return NoContent();
        }

        // POST api/participants/event/{eventId}/invite — שליחת הזמנות
        [HttpPost("event/{eventId}/invite")]
        public IActionResult SendInvitations(int eventId, [FromBody] InviteRequest req)
        {
            if (!_eventService.IsManager(eventId, CurrentUserId))
                return Forbid();
            _participantService.SendPendingInvitations(eventId, req.EventLink);
            return Ok(new { message = "Invitations sent." });
        }
    }

    public record AttendanceRequest(bool IsAttending);
    public record InviteRequest(string EventLink);
}
