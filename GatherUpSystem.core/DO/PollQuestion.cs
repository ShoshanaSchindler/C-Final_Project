using System.Xml.Serialization;
using GatherUp.Core.Interfaces;

namespace GatherUp.Core.DO
{
    public class PollQuestion : IEntity
    {
        [XmlAttribute]
        public int Id { get; set; }

        public string QuestionText { get; set; } = string.Empty;

        /// <summary>
        /// רשימת אפשרויות גנרית — מיוצגת כ-List of string לצורך תאימות XML Serialization.
        /// כל אפשרות מיוצגת כטקסט.
        /// </summary>
        public List<string> Options { get; set; } = new();

        // Dictionary serialized as list of Answer elements
        public List<Answer> Answers { get; set; } = new();

        public PollQuestion() { }

        public void Answer(int participantId, string selectedOption)
        {
            if (!Options.Contains(selectedOption))
                throw new ArgumentException("Selected option does not exist.");

            var existing = Answers.FirstOrDefault(a => a.ParticipantId == participantId);
            if (existing != null)
                existing.SelectedOption = selectedOption;
            else
                Answers.Add(new Answer { ParticipantId = participantId, SelectedOption = selectedOption });
        }
    }

    public class Answer
    {
        [XmlAttribute]
        public int ParticipantId { get; set; }
        public string SelectedOption { get; set; } = string.Empty;
    }
}
