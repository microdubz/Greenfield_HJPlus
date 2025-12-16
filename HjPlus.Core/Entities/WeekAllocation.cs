namespace HjPlus.Core.Entities
{
    public class WeekAllocation
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public int WeekNumber { get; set; }
        public int Month { get; set; }
        public double Weight { get; set; } // Százalék (pl. 0.2 a 20%-hoz)
        public int WorkDays { get; set; }
    }
}