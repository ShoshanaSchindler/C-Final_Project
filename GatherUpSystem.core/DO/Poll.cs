using System.Xml.Serialization;
using GatherUp.Core.Interfaces;

namespace GatherUp.Core.DO
{
    public class Poll : IEntity
    {
        [XmlAttribute]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime? ClosingDate { get; set; }
        public List<PollQuestion> Questions { get; set; } = new();

        public Poll() { }
    }
}
