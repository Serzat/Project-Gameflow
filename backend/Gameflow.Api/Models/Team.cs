using System.ComponentModel.DataAnnotations.Schema;
using Gameflow.Api.Dtos;

namespace Gameflow.Api.Models
{
    public class Team
    {
        public int Id { get; set; }

        public string Naam { get; set; } = string.Empty;

        // Selected resort type: beach, winter, cruise or city
        public string ResortType { get; set; } = string.Empty;

        public int CompetitieId { get; set; }

        // Het startprofiel waarmee dit team begint (verwijst naar een rij in ResortStartprofielen)
        public int StartprofielId { get; set; }
        public ResortStartprofiel? Startprofiel { get; set; }

        // Tijdelijk: de controllers gebruiken dit nog zolang de competities in het geheugen staan.
        // NotMapped = EF Core maakt hier geen kolom voor. Verdwijnt in een volgende stap.
        [NotMapped]
        public StartprofielResponse? Startwaarden { get; set; }
    }
}