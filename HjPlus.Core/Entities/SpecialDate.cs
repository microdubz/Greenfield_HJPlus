using System;

namespace HjPlus.Core.Entities
{
    public class SpecialDate
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }

        // True = Munkanap (pl. szombat), False = Pihenőnap (pl. ünnepnap hétköznap)
        public bool IsWorkDay { get; set; }

        public string Description { get; set; } = string.Empty; // Pl. "Március 15."
    }
}