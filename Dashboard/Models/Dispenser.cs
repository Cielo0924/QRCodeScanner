using System.ComponentModel.DataAnnotations.Schema;

namespace Dashboard.Models
{
    public class Dispenser
    {
        public string DispenserID { get; set; }
        [NotMapped]
        public string? StationID { get; set; }

        public string Location { get; set; }
        public string UnitID { get; set; }
        public string? QRCodeURL { get; set; } 
        public bool IsActive { get; set; }
        public DateTime DateAdded { get; set; }

        public string Status { get; set; } = "Active";

        public string LastRefill { get; set; } = "Not checked yet";
        public Unit Unit { get; set; }
        public string? QRCodeImageBase64 { get; set; }
    }

}
