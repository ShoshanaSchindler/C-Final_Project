using GatherUp.Core.DO;
using GatherUp.Core.Exceptions;
using GatherUp.Core.Interfaces;

namespace GatherUp.BL
{
    public record PollResults(Poll Poll, IEnumerable<QuestionResults> QuestionsResults);
    public record QuestionResults(PollQuestion Question, IEnumerable<(string Option, int Count, double Percentage)> Breakdown);

    public class PollService
    {
        private readonly IRepository<Poll> _polls;
        private readonly IRepository<Event> _events;
        private readonly IEmailService _emailService;
        private readonly IRepository<Participant> _participants;

        public event Action<int, string>? PollCreated;
        public event Action<int, int, int>? PollAnswerSubmitted;

        public PollService(
            IRepository<Poll> polls,
            IRepository<Event> events,
            IRepository<Participant> participants,
            IEmailService emailService)
        {
            _polls = polls;
            _events = events;
            _participants = participants;
            _emailService = emailService;
        }

        public Poll CreatePoll(int eventId, string name, DateTime closingDate,
            IEnumerable<(string QuestionText, List<string> Options)> questions)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ValidationException("Poll name is required.");
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            int newId = _polls.GetAll().Any() ? _polls.GetAll().Max(p => p.Id) + 1 : 1;
            var poll = new Poll
            {
                Id = newId,
                Name = name,
                ClosingDate = closingDate,
                Questions = questions.Select((q, i) => new PollQuestion
                {
                    Id = i + 1,
                    QuestionText = q.QuestionText,
                    Options = q.Options
                }).ToList()
            };
            _polls.Add(poll);
            ev.PollIds.Add(newId);
            _events.Update(ev);
            PollCreated?.Invoke(newId, name);
            return poll;
        }

        public void SubmitVote(int pollId, int questionId, int participantId, string selectedOption)
        {
            var poll = _polls.GetById(pollId) ?? throw new NotFoundException("Poll", pollId);
            if (poll.ClosingDate.HasValue && poll.ClosingDate.Value < DateTime.Now)
                throw new ValidationException("This poll is closed for voting.");
            var question = poll.Questions.FirstOrDefault(q => q.Id == questionId)
                ?? throw new NotFoundException("Question", questionId);
            question.Answer(participantId, selectedOption);
            _polls.Update(poll);
            PollAnswerSubmitted?.Invoke(pollId, questionId, participantId);
        }

        public PollResults GetPollResults(int pollId)
        {
            var poll = _polls.GetById(pollId) ?? throw new NotFoundException("Poll", pollId);
            var results = poll.Questions.Select(q =>
            {
                int total = q.Answers.Count;
                var breakdown = q.Options.Select(opt =>
                {
                    int count = q.Answers.Count(a => a.SelectedOption == opt);
                    double pct = total == 0 ? 0 : Math.Round((double)count / total * 100, 1);
                    return (opt, count, pct);
                });
                return new QuestionResults(q, breakdown);
            });
            return new PollResults(poll, results);
        }

        public bool IsPollOpen(int pollId) =>
            _polls.GetAll().Any(p => p.Id == pollId &&
                (!p.ClosingDate.HasValue || p.ClosingDate.Value >= DateTime.Now));

        public IEnumerable<Poll> GetEventPolls(int eventId)
        {
            var ev = _events.GetById(eventId) ?? throw new NotFoundException("Event", eventId);
            return _polls.GetAll().Where(p => ev.PollIds.Contains(p.Id));
        }

        public Poll GetById(int pollId) =>
            _polls.GetById(pollId) ?? throw new NotFoundException("Poll", pollId);
    }
}
