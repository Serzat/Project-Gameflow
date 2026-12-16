using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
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

        // JsonIgnore: de API stuurt de startwaarden hieronder al mee, niet nog een keer de hele entity
        [JsonIgnore]
        public ResortStartprofiel? Startprofiel { get; set; }

        // De startwaarden als DTO, gemaakt uit het startprofiel.
        // Alleen gevuld als het startprofiel is meegeladen met .Include(t => t.Startprofiel).
        // NotMapped = EF Core maakt hier geen kolom voor.
        [NotMapped]
        public StartprofielResponse? Startwaarden => Startprofiel is null ? null : new(
            Startprofiel.ResortType, Startprofiel.Locatie, Startprofiel.Startbudget,
            Startprofiel.AantalKamers, Startprofiel.AantalMedewerkers, Startprofiel.Bezettingsgraad,
            Startprofiel.Kamerprijs, Startprofiel.Gasttevredenheid, Startprofiel.Personeelstevredenheid,
            Startprofiel.Duurzaamheidsscore, Startprofiel.Marktaandeel);
    }
}