using System.ComponentModel;

namespace HjPlus.Core.Enums
{
    public enum InvoiceStatus
    {
        [Description("Igazgatói jóváhagyásra vár")]
        DirectorApproval = 0, // Ez a kezdőállapot felvétel után

        [Description("Titkárságvezetői jóváhagyásra vár")]
        SecretariatApproval = 1,

        [Description("Postázásra vár (Borítékolás)")]
        ReadyForPost = 2, // "Postába téve"

        [Description("Kipostázva / Lezárva")]
        Posted = 3 // KÉSZ
    }
}