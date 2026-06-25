using System.Xml.Serialization;
using GatherUp.Core.Interfaces;

namespace GatherUp.Core.DO
{
    [XmlInclude(typeof(EventManager))]
    [XmlInclude(typeof(EventHost))]
    [XmlInclude(typeof(Participant))]
    public abstract class Person : IEntity
    {
        [XmlAttribute]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        protected Person() { }
    }
}
