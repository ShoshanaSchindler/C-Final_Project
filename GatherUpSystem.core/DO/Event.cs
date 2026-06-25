using System.Xml.Serialization;
using GatherUp.Core.Interfaces;

namespace GatherUp.Core.DO
{
    public class Event : IEntity
    {
        [XmlAttribute]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string? Location { get; set; }
        public int EventManagerId { get; set; }
        public int EventHostId { get; set; }

        public List<int> ParticipantIds { get; set; } = new();
        public List<int> VendorAllocationIds { get; set; } = new();
        public List<int> PollIds { get; set; } = new();

        public Event() { }
    }
}
