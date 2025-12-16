namespace HjPlus.Core.Entities
{
    public class ProjectTopicCode
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string CodePattern { get; set; } = string.Empty; // Pl. "123*" vagy "AB??"
        public bool IsExclusion { get; set; } // True = NemKapcsolodoKod, False = KapcsolodoKod

        public Project? Project { get; set; }
    }
}