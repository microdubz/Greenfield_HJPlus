namespace HjPlus.Core.Entities
{
    public class ProjectHourBudget
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        // Melyik tevékenységre tervezünk? (YY kód, pl. "55")
        // Nem kötjük szigorúan ID-vel az ActivityDefinition-höz, 
        // hogy rugalmas maradjon, de a UI-n abból választunk.
        public string ActivityCode { get; set; } = string.Empty;

        // Hány órát terveztünk?
        public double PlannedHours { get; set; }
    }
}