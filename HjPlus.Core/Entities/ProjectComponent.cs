namespace HjPlus.Core.Entities
{
    public class ProjectComponent
    {
        public int Id { get; set; }
        public string Prefix { get; set; } = string.Empty; // Pl. "000" (XXX)
        public string Suffix { get; set; } = string.Empty; // Pl. "59" (ZZ)
        public string Name { get; set; } = string.Empty;   // Pl. "KE1 próbapad..."
    }
}