namespace HjPlus.Core.Entities
{
    public class CostCenter
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty; // Pl. "K100"
        public string Name { get; set; } = string.Empty; // Pl. "Anyagköltség"
    }
}