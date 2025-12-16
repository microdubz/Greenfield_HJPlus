namespace HjPlus.Core.Entities
{
    public class ActivityDefinition
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty; // Pl. "55"
        public string Name { get; set; } = string.Empty; // Pl. "Programozás"
        // Opcionális: Csoport (pl. "Villamos", "Gépész"), ha később kell
        public string Group { get; set; } = string.Empty;
    }
}