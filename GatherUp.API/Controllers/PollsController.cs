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
    public class PollsController : ControllerBase
    {
        private readonly PollService _pollService;
        private readonly EventService _eventService;

        public PollsController(PollService pollService, EventService eventService)
        {
            _pollService  = pollService;
            _eventService = eventService;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET api/polls/event/{eventId} — סקרי האירוע
        [AllowAnonymous]
        [HttpGet("event/{eventId}")]
        public IActionResult GetByEvent(int eventId) =>
            Ok(_pollService.GetEventPolls(eventId));

        // GET api/polls/{pollId} — פרטי סקר
        [AllowAnonymous]
        [HttpGet("{pollId}")]
        public IActionResult GetById(int pollId) =>
            Ok(_pollService.GetById(pollId));

        // GET api/polls/{pollId}/results — תוצאות
        [HttpGet("{pollId}/results")]
        public IActionResult GetResults(int pollId)
        {
            var results = _pollService.GetPollResults(pollId);
            return Ok(new
            {
                poll = results.Poll,
                questionsResults = results.QuestionsResults.Select(qr => new
                {
                    question = qr.Question,
                    breakdown = qr.Breakdown.Select(b => new
                    {
                        option = b.Option,
                        count = b.Count,
                        percentage = b.Percentage
                    })
                })
            });
        }

        // POST api/polls/event/{eventId} — יצירת סקר (רק מנהל)
        [HttpPost("event/{eventId}")]
        public IActionResult Create(int eventId, [FromBody] CreatePollRequest req)
        {
            if (!_eventService.IsManager(eventId, CurrentUserId))
                return Forbid();
            var questions = req.Questions.Select(q => (q.QuestionText, q.Options));
            var poll = _pollService.CreatePoll(eventId, req.Name, req.ClosingDate, questions);
            return CreatedAtAction(nameof(GetById), new { pollId = poll.Id }, poll);
        }

        // POST api/polls/{pollId}/vote — הצבעה
        [HttpPost("{pollId}/vote")]
        public IActionResult Vote(int pollId, [FromBody] VoteRequest req)
        {
            _pollService.SubmitVote(pollId, req.QuestionId, CurrentUserId, req.SelectedOption);
            return NoContent();
        }
    }

    public record PollQuestionRequest(string QuestionText, List<string> Options);
    public record CreatePollRequest(string Name, DateTime ClosingDate, List<PollQuestionRequest> Questions);
    public record VoteRequest(int QuestionId, string SelectedOption);
}
